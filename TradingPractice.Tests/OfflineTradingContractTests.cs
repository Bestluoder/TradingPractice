using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;

namespace TradingPractice.Tests
{
    [TestClass]
    public class OfflineTradingContractTests
    {
        private static readonly DateTimeOffset Time =
            new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);

        [TestMethod]
        public void Report_PartialFill_PreservesUnfilledAndActiveSix()
        {
            var report = Report(OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m);

            Assert.AreEqual(10L, report.OriginalQuantity);
            Assert.AreEqual(4L, report.LastFillQuantity);
            Assert.AreEqual(4L, report.CumulativeFilledQuantity);
            Assert.AreEqual(0L, report.CancelledQuantity);
            Assert.AreEqual(6L, report.UnfilledQuantity);
            Assert.AreEqual(6L, report.ActiveRemainingQuantity);
            Assert.AreEqual((decimal?)100m, report.LastFillPrice);
            Assert.AreEqual(OrderStatus.PartiallyFilled, report.Status);
        }

        [TestMethod]
        public void Report_Cancelled_PreservesUnfilledSixButActiveZero()
        {
            var report = Report(OrderReportKind.Cancelled, OrderStatus.Cancelled, 10, 0, 4, 6);

            Assert.AreEqual(10L, report.OriginalQuantity);
            Assert.AreEqual(0L, report.LastFillQuantity);
            Assert.AreEqual(4L, report.CumulativeFilledQuantity);
            Assert.AreEqual(6L, report.CancelledQuantity);
            Assert.AreEqual(6L, report.UnfilledQuantity);
            Assert.AreEqual(0L, report.ActiveRemainingQuantity);
            Assert.AreEqual(OrderStatus.Cancelled, report.Status);
            Assert.IsNull(report.LastFillPrice);
            Assert.AreEqual("TP-1", report.ClientOrderId);
            Assert.AreEqual("CORE-1", report.CoreOrderId);
            Assert.AreEqual(Time, report.VirtualTimeUtc);
            Assert.AreEqual(1L, report.EventSequence);
        }

        [TestMethod]
        public void Report_InvalidQuantities_AreRejectedWithoutOverflow()
        {
            long[][] invalid =
            {
                new long[] { 0, 0, 0, 0 }, new long[] { -1, 0, 0, 0 },
                new long[] { 10, -1, 4, 0 }, new long[] { 10, 0, -1, 0 },
                new long[] { 10, 0, 4, -1 }, new long[] { 10, 0, 11, 0 },
                new long[] { 10, 5, 4, 0 }, new long[] { 10, 0, 4, 7 },
                new long[] { long.MaxValue, 0, long.MaxValue, 1 }
            };
            foreach (long[] quantities in invalid)
            {
                Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                    Report(OrderReportKind.Fill, OrderStatus.PartiallyFilled,
                        quantities[0], quantities[1], quantities[2], quantities[3], 100m));
            }
        }

        [TestMethod]
        public void Report_InconsistentStatusKindAndFill_AreRejected()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Cancelled, OrderStatus.Cancelled, 10, 0, 4, 5));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 4, 4, 1, 100m));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Accepted, OrderStatus.Pending, 10, 0, 0, 0));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Accepted, OrderStatus.Submitted, 10, 0, 4, 0));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Fill, OrderStatus.Filled, 10, 4, 4, 0, 100m));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 0, 4, 0, 100m));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 4, 4, 0));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 4, 4, 0, 0m));
            Assert.ThrowsException<ArgumentException>(() =>
                Report(OrderReportKind.Cancelled, OrderStatus.Cancelled, 10, 0, 4, 6, 100m));
            Assert.ThrowsException<ArgumentException>(() =>
                Report((OrderReportKind)999, OrderStatus.Submitted, 10, 0, 0, 0));
        }

        [TestMethod]
        public void Report_AcceptedFilledAndRejected_HaveDistinctSemantics()
        {
            var accepted = Report(OrderReportKind.Accepted, OrderStatus.Submitted, 10, 0, 0, 0);
            var filled = Report(OrderReportKind.Fill, OrderStatus.Filled, 10, 6, 10, 0, 99m);
            var rejected = new OrderReport("TP-1", null, OrderReportKind.Rejected,
                OrderStatus.Rejected, 10, 0, 0, 0, null, null, 2, "NOT_READY", "Replay is not loaded.");

            Assert.AreEqual(OrderStatus.Submitted, accepted.Status);
            Assert.AreEqual(10L, accepted.ActiveRemainingQuantity);
            Assert.AreEqual(0L, accepted.CumulativeFilledQuantity);
            Assert.AreEqual(0L, filled.UnfilledQuantity);
            Assert.AreEqual(0L, filled.ActiveRemainingQuantity);
            Assert.AreEqual(10L, rejected.UnfilledQuantity);
            Assert.AreEqual(0L, rejected.ActiveRemainingQuantity);
            Assert.IsNull(rejected.CoreOrderId);
            Assert.IsNull(rejected.VirtualTimeUtc);
            Assert.AreEqual("NOT_READY", rejected.ErrorCode);
            Assert.AreEqual("Replay is not loaded.", rejected.ErrorMessage);
        }

        [TestMethod]
        public void Report_LongMaximumQuantity_DoesNotOverflow()
        {
            var report = Report(OrderReportKind.Cancelled, OrderStatus.Cancelled,
                long.MaxValue, 0, 4, long.MaxValue - 4);
            Assert.AreEqual(9223372036854775803L, report.UnfilledQuantity);
            Assert.AreEqual(0L, report.ActiveRemainingQuantity);
        }

        [TestMethod]
        public void Commands_PreserveCaseSensitiveIdsAndLongQuantities()
        {
            var submit = new SubmitLimitOrderCommand("TP-1", "AAPL", OrderSide.Buy, 100m, 10L, 1);
            var lower = new SubmitLimitOrderCommand("tp-1", "AAPL", OrderSide.Sell, 99m, long.MaxValue, long.MaxValue);
            var cancel = new CancelOrderCommand("TP-1", "CORE-1", 2);
            Assert.AreEqual(1L, submit.CommandSequence);
            Assert.AreEqual(2L, cancel.CommandSequence);
            Assert.AreEqual(long.MaxValue, lower.CommandSequence);
            Assert.AreEqual("TP-1", submit.ClientOrderId);
            Assert.AreEqual("tp-1", lower.ClientOrderId);
            Assert.IsFalse(StringComparer.Ordinal.Equals(submit.ClientOrderId, lower.ClientOrderId));
            Assert.AreEqual("AAPL", submit.Symbol);
            Assert.AreEqual(OrderSide.Buy, submit.Side);
            Assert.AreEqual(100m, submit.LimitPrice);
            Assert.AreEqual(10L, submit.OriginalQuantity);
            Assert.AreEqual(long.MaxValue, lower.OriginalQuantity);
            Assert.AreEqual("CORE-1", cancel.CoreOrderId);
            Assert.AreEqual("TP-1", cancel.ClientOrderId);
            Assert.ThrowsException<ArgumentException>(() => new CancelOrderCommand(" ", "CORE-1", 2));
            Assert.ThrowsException<ArgumentException>(() => new CancelOrderCommand("TP-1", null, 2));
            Assert.ThrowsException<ArgumentException>(() => new SubmitLimitOrderCommand("TP-1", " ", OrderSide.Buy, 100m, 10, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new SubmitLimitOrderCommand("TP-1", "AAPL", (OrderSide)999, 100m, 10, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new SubmitLimitOrderCommand("TP-1", "AAPL", OrderSide.Buy, 0m, 10, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new SubmitLimitOrderCommand("TP-1", "AAPL", OrderSide.Buy, 100m, -1, 1));
        }

        [TestMethod]
        public void CommandResult_AcceptanceIsSeparateFromOrderStateAndRequiresDiagnosticsOnFailure()
        {
            var accepted = new OrderCommandResult("TP-1", "CORE-1", true, 1);
            var rejected = new OrderCommandResult("TP-1", null, false, 17, "REPLAY_STARTED", "Submission is closed.");
            Assert.AreEqual(1L, accepted.CommandSequence);
            Assert.AreEqual(17L, rejected.CommandSequence);
            Assert.IsTrue(accepted.IsAccepted);
            Assert.AreEqual("CORE-1", accepted.CoreOrderId);
            Assert.IsFalse(rejected.IsAccepted);
            Assert.AreEqual("REPLAY_STARTED", rejected.ErrorCode);
            Assert.AreEqual("Submission is closed.", rejected.ErrorMessage);
            Assert.ThrowsException<ArgumentException>(() => new OrderCommandResult("TP-1", null, true, 1));
            Assert.ThrowsException<ArgumentException>(() => new OrderCommandResult("TP-1", null, false, 1));
            Assert.ThrowsException<ArgumentException>(() => new OrderCommandResult("TP-1", "CORE-1", true, 1, "ERROR", "Failure"));
        }

        [TestMethod]
        public void CommandsAndResults_NonPositiveSequences_AreRejected()
        {
            foreach (long sequence in new[] { 0L, -1L, long.MinValue })
            {
                Assert.AreEqual("commandSequence", Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                    new SubmitLimitOrderCommand("TP-1", "AAPL", OrderSide.Buy, 100m, 10, sequence)).ParamName);
                Assert.AreEqual("commandSequence", Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                    new CancelOrderCommand("TP-1", "CORE-1", sequence)).ParamName);
                Assert.AreEqual("commandSequence", Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                    new OrderCommandResult("TP-1", "CORE-1", true, sequence)).ParamName);
                Assert.AreEqual("commandSequence", Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                    new OrderCommandResult("TP-1", null, false, sequence, "REJECTED", "Rejected.")).ParamName);
            }
        }

        [TestMethod]
        public void CommandSequences_AreRequiredReadOnlyAndNotOrderReportFields()
        {
            foreach (Type type in new[] { typeof(SubmitLimitOrderCommand), typeof(CancelOrderCommand), typeof(OrderCommandResult) })
            {
                var property = type.GetProperty("CommandSequence");
                Assert.IsNotNull(property);
                Assert.AreEqual(typeof(long), property.PropertyType);
                Assert.IsFalse(property.CanWrite);
                foreach (var constructor in type.GetConstructors())
                {
                    var parameter = constructor.GetParameters().Single(item => item.Name == "commandSequence");
                    Assert.AreEqual(typeof(long), parameter.ParameterType);
                    Assert.IsFalse(parameter.IsOptional);
                    Assert.IsFalse(parameter.HasDefaultValue);
                }
            }
            Assert.IsNull(typeof(OrderReport).GetProperty("CommandSequence"));
        }

        [TestMethod]
        public void Report_IdentitySequenceAndDiagnostics_AreValidatedAndTimeIsUtc()
        {
            Assert.ThrowsException<ArgumentException>(() => new OrderReport(" ", "CORE-1",
                OrderReportKind.Accepted, OrderStatus.Submitted, 10, 0, 0, 0, null, Time, 1));
            Assert.ThrowsException<ArgumentException>(() => new OrderReport("TP-1", null,
                OrderReportKind.Accepted, OrderStatus.Submitted, 10, 0, 0, 0, null, Time, 1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new OrderReport("TP-1", "CORE-1",
                OrderReportKind.Accepted, OrderStatus.Submitted, 10, 0, 0, 0, null, Time, 0));
            Assert.ThrowsException<ArgumentException>(() => new OrderReport("TP-1", null,
                OrderReportKind.Rejected, OrderStatus.Rejected, 10, 0, 0, 0, null, Time, 1));
            var report = new OrderReport("TP-1", "CORE-1", OrderReportKind.Accepted,
                OrderStatus.Submitted, 10, 0, 0, 0, null, Time.ToOffset(TimeSpan.FromHours(8)), 1);
            Assert.AreEqual(TimeSpan.Zero, report.VirtualTimeUtc.Value.Offset);
            Assert.AreEqual(Time, report.VirtualTimeUtc);
        }

        [TestMethod]
        public void EventAndAdvanceResult_AreReadOnlySnapshotsWithValidatedProgress()
        {
            var report = Report(OrderReportKind.Cancelled, OrderStatus.Cancelled, 10, 0, 4, 6);
            Assert.AreSame(report, new OrderReportEventArgs(report).Report);
            Assert.ThrowsException<ArgumentNullException>(() => new OrderReportEventArgs(null));
            var result = new ReplayAdvanceResult(Time, 1, true, 3);
            Assert.AreEqual((DateTimeOffset?)Time, result.VirtualTimeUtc);
            Assert.AreEqual(1, result.ProcessedTickCount);
            Assert.IsTrue(result.IsCompleted);
            Assert.AreEqual(3L, result.LastEventSequence);
            Assert.IsNull(new ReplayAdvanceResult(null, 0, true, 0).VirtualTimeUtc);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ReplayAdvanceResult(Time, -1, false, 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ReplayAdvanceResult(Time, 0, false, -1));

            foreach (Type type in new[] { typeof(SubmitLimitOrderCommand), typeof(CancelOrderCommand),
                typeof(OrderCommandResult), typeof(OrderReport), typeof(OrderReportEventArgs), typeof(ReplayAdvanceResult) })
            {
                Assert.IsTrue(type.IsSealed);
                Assert.IsTrue(type.GetProperties().All(property => !property.CanWrite));
            }
        }

        [TestMethod]
        public void EnvironmentInterface_ExposesOnlySynchronousCoreContracts()
        {
            Type type = typeof(IOfflineTradingEnvironment);
            Assert.IsTrue(type.IsInterface);
            Assert.AreEqual(typeof(void), type.GetMethod("LoadReplay", new[] { typeof(string) }).ReturnType);
            Assert.AreEqual(typeof(OrderCommandResult), type.GetMethod("SubmitLimitOrder", new[] { typeof(SubmitLimitOrderCommand) }).ReturnType);
            Assert.AreEqual(typeof(void), type.GetMethod("StartReplay", Type.EmptyTypes).ReturnType);
            Assert.AreEqual(typeof(ReplayAdvanceResult), type.GetMethod("Advance", new[] { typeof(TimeSpan) }).ReturnType);
            Assert.AreEqual(typeof(OrderCommandResult), type.GetMethod("CancelOrder", new[] { typeof(CancelOrderCommand) }).ReturnType);
            Assert.AreEqual(typeof(EventHandler<OrderReportEventArgs>), type.GetEvent("OrderReported").EventHandlerType);
            Assert.IsFalse(type.Assembly.GetReferencedAssemblies().Any(reference =>
                reference.Name.StartsWith("MarketReplayLab", StringComparison.Ordinal)
                || reference.Name == "PresentationFramework" || reference.Name == "PresentationCore"
                || reference.Name == "WindowsBase"));
        }

        private static OrderReport Report(OrderReportKind kind, OrderStatus status,
            long original, long lastFill, long filled, long cancelled, decimal? price = null)
        {
            return new OrderReport("TP-1", "CORE-1", kind, status,
                original, lastFill, filled, cancelled, price, Time, 1);
        }
    }
}
