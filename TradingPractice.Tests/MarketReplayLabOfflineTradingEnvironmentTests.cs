using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.Integration;

namespace TradingPractice.Tests
{
    [TestClass]
    public class MarketReplayLabOfflineTradingEnvironmentTests
    {
        private const string Csv = "TimestampUtc,Symbol,Price,Volume\n"
            + "2026-09-14T01:30:00.0000000+00:00,AAPL,100,4\n"
            + "2026-09-14T01:30:01.0000000+00:00,AAPL,99,6\n";
        private static readonly DateTimeOffset FirstTime =
            new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);

        [TestMethod]
        public void RealCsv_PartialFillThenCancel_ReportsTenFourSixAndNoLaterFill()
        {
            WithCsv(path =>
            {
                IOfflineTradingEnvironment environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                environment.LoadReplay(path);
                Assert.AreEqual(0, reports.Count);

                var accepted = environment.SubmitLimitOrder(Buy("TP-1", 1));
                Assert.IsTrue(accepted.IsAccepted);
                Assert.AreEqual(1L, accepted.CommandSequence);
                Assert.AreEqual("TP-1", accepted.CoreOrderId);
                Assert.AreEqual(1, reports.Count);
                AssertReport(reports[0], OrderReportKind.Accepted, OrderStatus.Submitted,
                    1, 0, 0, 0, 10, 10, null);

                environment.StartReplay();
                Assert.AreEqual(1, reports.Count);
                ReplayAdvanceResult first = environment.Advance(TimeSpan.Zero);
                Assert.AreEqual(1, first.ProcessedTickCount);
                Assert.IsFalse(first.IsCompleted);
                Assert.AreEqual(2L, first.LastEventSequence);
                Assert.AreEqual(2, reports.Count);
                AssertReport(reports[1], OrderReportKind.Fill, OrderStatus.PartiallyFilled,
                    2, 4, 4, 0, 6, 6, 100m);

                var cancelled = environment.CancelOrder(new CancelOrderCommand("TP-1", "TP-1", 2));
                Assert.IsTrue(cancelled.IsAccepted);
                Assert.AreEqual(2L, cancelled.CommandSequence);
                Assert.AreEqual(3, reports.Count);
                AssertReport(reports[2], OrderReportKind.Cancelled, OrderStatus.Cancelled,
                    3, 0, 4, 6, 6, 0, null);

                ReplayAdvanceResult second = environment.Advance(TimeSpan.FromSeconds(1));
                Assert.AreEqual(1, second.ProcessedTickCount);
                Assert.IsTrue(second.IsCompleted);
                Assert.AreEqual((DateTimeOffset?)FirstTime.AddSeconds(1), second.VirtualTimeUtc);
                Assert.AreEqual(3L, second.LastEventSequence);
                Assert.AreEqual(3, reports.Count);
                Assert.AreEqual(4L, reports[2].CumulativeFilledQuantity);
                CollectionAssert.AreEqual(new[] { OrderReportKind.Accepted, OrderReportKind.Fill,
                    OrderReportKind.Cancelled }, reports.Select(report => report.Kind).ToArray());
            });
        }

        [TestMethod]
        public void SubmitAfterStart_RejectsNewIdAndDoesNotEnterSession()
        {
            WithCsv(path =>
            {
                var environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                environment.LoadReplay(path);
                environment.StartReplay();
                var rejected = environment.SubmitLimitOrder(Buy("LATE-1", 17));
                Assert.IsFalse(rejected.IsAccepted);
                Assert.AreEqual(17L, rejected.CommandSequence);
                Assert.AreEqual("REPLAY_STARTED", rejected.ErrorCode);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rejected.ErrorMessage));
                Assert.AreEqual(1, reports.Count);
                Assert.AreEqual(OrderReportKind.Rejected, reports[0].Kind);
                Assert.AreEqual(OrderStatus.Rejected, reports[0].Status);
                Assert.AreEqual(1L, reports[0].EventSequence);
                Assert.AreEqual(0L, reports[0].ActiveRemainingQuantity);
                var progress = environment.Advance(TimeSpan.FromSeconds(1));
                Assert.AreEqual(2, progress.ProcessedTickCount);
                Assert.AreEqual(1, reports.Count);
                Assert.AreEqual(0L, reports[0].CumulativeFilledQuantity);
                var cancel = environment.CancelOrder(new CancelOrderCommand("LATE-1", "LATE-1", 18));
                Assert.IsFalse(cancel.IsAccepted);
                Assert.AreEqual(18L, cancel.CommandSequence);
                Assert.AreEqual("ORDER_NOT_FOUND", cancel.ErrorCode);
            });
        }

        [TestMethod]
        public void AdvanceAcrossTwoTicks_PublishesIntermediatePartialThenFilledSnapshots()
        {
            WithCsv(path =>
            {
                var environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                environment.LoadReplay(path);
                environment.SubmitLimitOrder(Buy("TP-1", 1));
                environment.StartReplay();
                var progress = environment.Advance(TimeSpan.FromSeconds(1));
                Assert.AreEqual(2, progress.ProcessedTickCount);
                Assert.AreEqual(3, reports.Count);
                AssertReport(reports[1], OrderReportKind.Fill, OrderStatus.PartiallyFilled,
                    2, 4, 4, 0, 6, 6, 100m);
                Assert.AreEqual(OrderStatus.Filled, reports[2].Status);
                Assert.AreEqual(3L, reports[2].EventSequence);
                Assert.AreEqual(6L, reports[2].LastFillQuantity);
                Assert.AreEqual(10L, reports[2].CumulativeFilledQuantity);
                Assert.AreEqual(0L, reports[2].UnfilledQuantity);
                Assert.AreEqual(0L, reports[2].ActiveRemainingQuantity);
                Assert.AreEqual((decimal?)99m, reports[2].LastFillPrice);
                Assert.AreEqual((DateTimeOffset?)FirstTime.AddSeconds(1), reports[2].VirtualTimeUtc);
                var cancel = environment.CancelOrder(new CancelOrderCommand("TP-1", "TP-1", 23));
                Assert.IsFalse(cancel.IsAccepted);
                Assert.AreEqual(23L, cancel.CommandSequence);
                Assert.AreEqual("ORDER_FILLED", cancel.ErrorCode);
                Assert.AreEqual(3, reports.Count);
            });
        }

        [TestMethod]
        public void Ids_AreOrdinalAndDuplicateOrPaddedRequestsDoNotChangeExistingOrder()
        {
            WithCsv(path =>
            {
                var environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                environment.LoadReplay(path);
                Assert.IsTrue(environment.SubmitLimitOrder(Buy("TP-1", 1)).IsAccepted);
                Assert.IsTrue(environment.SubmitLimitOrder(Buy("tp-1", 2)).IsAccepted);
                var duplicate = environment.SubmitLimitOrder(Buy("TP-1", 31));
                Assert.AreEqual("DUPLICATE_ORDER_ID", duplicate.ErrorCode);
                Assert.AreEqual(31L, duplicate.CommandSequence);
                Assert.AreEqual(2, reports.Count);
                var padded = environment.SubmitLimitOrder(Buy(" TP-1 ", 32));
                Assert.AreEqual("INVALID_ORDER_ID", padded.ErrorCode);
                Assert.AreEqual(32L, padded.CommandSequence);
                Assert.AreEqual(" TP-1 ", reports[2].ClientOrderId);
                var mismatch = environment.CancelOrder(new CancelOrderCommand("TP-1", "tp-1", 33));
                Assert.IsFalse(mismatch.IsAccepted);
                Assert.AreEqual(33L, mismatch.CommandSequence);
                environment.StartReplay();
                environment.Advance(TimeSpan.FromSeconds(1));
                Assert.AreEqual(5, reports.Count);
                Assert.AreEqual("TP-1", reports[3].ClientOrderId);
                Assert.AreEqual("TP-1", reports[4].ClientOrderId);
                Assert.AreEqual(10L, reports[4].CumulativeFilledQuantity);
            });
        }

        [TestMethod]
        public void CancelBeforeStartAndRepeatedCancel_UsesCoreCancellationWithoutDuplicateReports()
        {
            WithCsv(path =>
            {
                var environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                environment.LoadReplay(path);
                environment.SubmitLimitOrder(Buy("TP-1", 1));
                var cancelled = environment.CancelOrder(new CancelOrderCommand("TP-1", "TP-1", 2));
                var repeated = environment.CancelOrder(new CancelOrderCommand("TP-1", "TP-1", 9));
                Assert.IsTrue(cancelled.IsAccepted);
                Assert.AreEqual(2L, cancelled.CommandSequence);
                Assert.IsTrue(repeated.IsAccepted);
                Assert.AreEqual(9L, repeated.CommandSequence);
                Assert.AreEqual(2, reports.Count);
                AssertReport(reports[1], OrderReportKind.Cancelled, OrderStatus.Cancelled,
                    2, 0, 0, 10, 10, 0, null);
                environment.StartReplay();
                Assert.AreEqual(2, environment.Advance(TimeSpan.FromSeconds(1)).ProcessedTickCount);
                Assert.AreEqual(2, reports.Count);
            });
        }

        [TestMethod]
        public void LoadReplay_FreezesCsvAndFailedReloadPreservesStateWhileSuccessfulReloadResetsIt()
        {
            WithCsv(path =>
            {
                var environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                environment.LoadReplay(path);
                environment.SubmitLimitOrder(Buy("TP-1", 1));
                File.WriteAllText(path, "invalid header", new UTF8Encoding(false));
                try
                {
                    environment.LoadReplay(path);
                    Assert.Fail("Malformed CSV must fail to load.");
                }
                catch (FormatException)
                {
                    // Preserve the actual infrastructure format exception without a test reference to it.
                }
                environment.StartReplay();
                environment.Advance(TimeSpan.Zero);
                Assert.AreEqual(4L, reports[1].CumulativeFilledQuantity);
                File.WriteAllText(path, Csv, new UTF8Encoding(false));
                environment.LoadReplay(path);
                Assert.IsTrue(environment.SubmitLimitOrder(Buy("TP-1", 1)).IsAccepted);
                Assert.AreEqual(1L, reports[2].EventSequence);
                Assert.AreEqual(0L, reports[2].CumulativeFilledQuantity);
                Assert.AreEqual(OrderStatus.Submitted, reports[2].Status);
            });
        }

        [TestMethod]
        public void SellMappingAndLifecycle_UseSameSynchronousContract()
        {
            WithCsv(path =>
            {
                var environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                Assert.ThrowsException<InvalidOperationException>(() => environment.StartReplay());
                Assert.ThrowsException<InvalidOperationException>(() => environment.Advance(TimeSpan.Zero));
                var early = environment.SubmitLimitOrder(Buy("EARLY", 41));
                Assert.AreEqual("REPLAY_NOT_LOADED", early.ErrorCode);
                Assert.AreEqual(41L, early.CommandSequence);
                environment.LoadReplay(path);
                environment.SubmitLimitOrder(new SubmitLimitOrderCommand("SELL", "AAPL", OrderSide.Sell, 100m, 10, 42));
                environment.StartReplay();
                Assert.ThrowsException<InvalidOperationException>(() => environment.StartReplay());
                Assert.ThrowsException<ArgumentOutOfRangeException>(() => environment.Advance(TimeSpan.FromTicks(-1)));
                environment.Advance(TimeSpan.FromSeconds(1));
                Assert.AreEqual(3, reports.Count);
                Assert.AreEqual(4L, reports[2].CumulativeFilledQuantity);
                Assert.AreEqual(OrderStatus.PartiallyFilled, reports[2].Status);
                Assert.AreEqual(0, environment.Advance(TimeSpan.Zero).ProcessedTickCount);
            });
        }

        [TestMethod]
        public void CommandSequence_RepeatedAndNonMonotonicValues_DoNotControlEventOrder()
        {
            WithCsv(path =>
            {
                var environment = new MarketReplayLabOfflineTradingEnvironment();
                var reports = Observe(environment);
                environment.LoadReplay(path);
                var first = environment.SubmitLimitOrder(Buy("FIRST", long.MaxValue));
                var second = environment.SubmitLimitOrder(Buy("SECOND", 7));
                var cancelled = environment.CancelOrder(new CancelOrderCommand("FIRST", "FIRST", 7));
                Assert.IsTrue(first.IsAccepted);
                Assert.IsTrue(second.IsAccepted);
                Assert.IsTrue(cancelled.IsAccepted);
                Assert.AreEqual(long.MaxValue, first.CommandSequence);
                Assert.AreEqual(7L, second.CommandSequence);
                Assert.AreEqual(7L, cancelled.CommandSequence);
                CollectionAssert.AreEqual(new long[] { 1, 2, 3 }, reports.Select(report => report.EventSequence).ToArray());
                CollectionAssert.AreEqual(new[] { "FIRST", "SECOND", "FIRST" }, reports.Select(report => report.ClientOrderId).ToArray());
                Assert.AreEqual(OrderReportKind.Cancelled, reports[2].Kind);
            });
        }

        private static SubmitLimitOrderCommand Buy(string id, long commandSequence)
        {
            return new SubmitLimitOrderCommand(id, "AAPL", OrderSide.Buy, 100m, 10, commandSequence);
        }

        private static List<OrderReport> Observe(IOfflineTradingEnvironment environment)
        {
            var reports = new List<OrderReport>();
            int callerThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
            environment.OrderReported += (sender, args) =>
            {
                Assert.AreSame(environment, sender);
                Assert.AreEqual(callerThread, System.Threading.Thread.CurrentThread.ManagedThreadId);
                reports.Add(args.Report);
            };
            return reports;
        }

        private static void AssertReport(OrderReport report, OrderReportKind kind, OrderStatus status,
            long sequence, long lastFill, long filled, long cancelled, long unfilled, long active, decimal? price)
        {
            Assert.AreEqual("TP-1", report.ClientOrderId);
            Assert.AreEqual("TP-1", report.CoreOrderId);
            Assert.AreEqual(kind, report.Kind);
            Assert.AreEqual(status, report.Status);
            Assert.AreEqual(sequence, report.EventSequence);
            Assert.AreEqual(10L, report.OriginalQuantity);
            Assert.AreEqual(lastFill, report.LastFillQuantity);
            Assert.AreEqual(filled, report.CumulativeFilledQuantity);
            Assert.AreEqual(cancelled, report.CancelledQuantity);
            Assert.AreEqual(unfilled, report.UnfilledQuantity);
            Assert.AreEqual(active, report.ActiveRemainingQuantity);
            Assert.AreEqual(price, report.LastFillPrice);
            Assert.AreEqual((DateTimeOffset?)FirstTime, report.VirtualTimeUtc);
            Assert.IsNull(report.ErrorCode);
            Assert.IsNull(report.ErrorMessage);
        }

        private static void WithCsv(Action<string> test)
        {
            string path = Path.Combine(Path.GetTempPath(), "TradingPractice-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                File.WriteAllText(path, Csv, new UTF8Encoding(false));
                test(path);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
