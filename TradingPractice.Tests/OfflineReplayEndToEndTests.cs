using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.Integration;
using TradingPractice.Wpf.ViewModels;

namespace TradingPractice.Tests
{
    [TestClass]
    public class OfflineReplayEndToEndTests
    {
        [TestMethod]
        public void DeployedSample_ThroughViewModelAndRealAdapter_PartialFillCancelAndNoLaterFill()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "Samples", "partial-fill-cancel.csv");
            Assert.IsTrue(File.Exists(path), "The deployed WPF sample CSV must be available.");
            CollectionAssert.AreEqual(new[]
            {
                "TimestampUtc,Symbol,Price,Volume",
                "2026-09-14T01:30:00.0000000+00:00,AAPL,100,4",
                "2026-09-14T01:30:01.0000000+00:00,AAPL,99,6"
            }, File.ReadAllLines(path));

            var adapter = new MarketReplayLabOfflineTradingEnvironment();
            var observed = new ObservedEnvironment(adapter);
            var reports = new List<OrderReport>();
            adapter.OrderReported += (sender, args) => reports.Add(args.Report);
            var dispatcher = new TestDispatcher();
            using (var vm = new MainWindowViewModel(observed, dispatcher))
            {
                vm.ReplayCsvPath = path;
                vm.LoadReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayLoaded);
                Assert.IsFalse(vm.IsReplayStarted);
                vm.Symbol = "AAPL";
                vm.SelectedSide = OrderSide.Buy;
                vm.PriceText = "100";
                vm.QuantityText = "10";
                vm.SubmitCommand.Execute(null);
                Assert.AreEqual(1, vm.Orders.Count);
                Order order = vm.Orders[0];
                vm.SelectedOrder = order;
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                Assert.AreEqual("TP-1", order.CoreOrderId);
                Assert.AreEqual(10L, order.ActiveRemainingQuantity);
                Assert.AreEqual(1L, observed.Results[0].CommandSequence);
                Assert.AreEqual(1L, observed.SubmitSequence);
                Assert.IsTrue(observed.Results[0].IsAccepted);
                Assert.AreEqual(OrderReportKind.Accepted, reports[0].Kind);
                Assert.AreEqual(1L, reports[0].EventSequence);
                Assert.IsTrue(vm.StartReplayCommand.CanExecute(null));
                vm.StartReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayStarted);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                vm.ReplayAdvanceMilliseconds = 0;
                vm.AdvanceReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.PartiallyFilled, order.Status);
                Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(6L, order.ActiveRemainingQuantity);
                Assert.AreEqual((decimal?)100m, order.LastFillPrice);
                var firstTime = new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);
                Assert.AreEqual((DateTimeOffset?)firstTime, order.LastFillTimeUtc);
                Assert.AreEqual((DateTimeOffset?)firstTime, vm.ReplayVirtualTimeUtc);
                Assert.AreEqual(4L, reports[1].LastFillQuantity);
                Assert.AreEqual(4L, reports[1].CumulativeFilledQuantity);
                Assert.AreEqual((decimal?)100m, reports[1].LastFillPrice);
                Assert.AreEqual(2L, reports[1].EventSequence);
                Assert.IsFalse(vm.IsReplayCompleted);

                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(2L, observed.CancelSequence);
                Assert.AreEqual(2L, observed.Results[1].CommandSequence);
                Assert.IsTrue(observed.Results[1].IsAccepted);
                Assert.AreEqual(OrderStatus.Cancelled, order.Status);
                Assert.AreEqual(6L, reports[2].CancelledQuantity);
                Assert.AreEqual(3L, reports[2].EventSequence);
                vm.ReplayAdvanceMilliseconds = 1000;
                vm.AdvanceReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(2, observed.Progress.Count);
                Assert.AreEqual(1, observed.Progress[0].ProcessedTickCount);
                Assert.AreEqual(1, observed.Progress[1].ProcessedTickCount);
                Assert.AreEqual(3, reports.Count);
                CollectionAssert.AreEqual(new[] { OrderReportKind.Accepted, OrderReportKind.Fill,
                    OrderReportKind.Cancelled }, reports.ConvertAll(report => report.Kind));
                Assert.AreEqual(10L, order.Quantity);
                Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.CancelledQuantity);
                Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(0L, order.ActiveRemainingQuantity);
                Assert.AreEqual(3L, order.LastAppliedEventSequence);
                Assert.AreEqual((decimal?)100m, order.LastFillPrice);
                Assert.AreEqual((DateTimeOffset?)firstTime, order.LastFillTimeUtc);
                Assert.AreEqual((DateTimeOffset?)new DateTimeOffset(2026, 9, 14, 1, 30, 1,
                    TimeSpan.Zero), vm.ReplayVirtualTimeUtc);
                Assert.IsTrue(vm.IsReplayLoaded);
                Assert.IsTrue(vm.IsReplayStarted);
                Assert.IsTrue(vm.IsReplayCompleted);
                Assert.IsFalse(vm.AdvanceReplayCommand.CanExecute(null));
                Assert.AreEqual(string.Empty, vm.ReplayErrorMessage);
            }
        }

        // Observation only: every call and event uses the real adapter without simulated outcomes.
        private sealed class ObservedEnvironment : IOfflineTradingEnvironment
        {
            private readonly IOfflineTradingEnvironment _inner;
            public ObservedEnvironment(IOfflineTradingEnvironment inner) { _inner = inner; }
            public readonly List<OrderCommandResult> Results = new List<OrderCommandResult>();
            public readonly List<ReplayAdvanceResult> Progress = new List<ReplayAdvanceResult>();
            public long SubmitSequence;
            public long CancelSequence;
            public event EventHandler<OrderReportEventArgs> OrderReported
            {
                add { _inner.OrderReported += value; }
                remove { _inner.OrderReported -= value; }
            }
            public void LoadReplay(string path) { _inner.LoadReplay(path); }
            public void StartReplay() { _inner.StartReplay(); }
            public ReplayAdvanceResult Advance(TimeSpan elapsed)
            {
                ReplayAdvanceResult result = _inner.Advance(elapsed);
                Progress.Add(result);
                return result;
            }
            public OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command)
            {
                SubmitSequence = command.CommandSequence;
                OrderCommandResult result = _inner.SubmitLimitOrder(command);
                Results.Add(result);
                return result;
            }
            public OrderCommandResult CancelOrder(CancelOrderCommand command)
            {
                CancelSequence = command.CommandSequence;
                OrderCommandResult result = _inner.CancelOrder(command);
                Results.Add(result);
                return result;
            }
        }

        private sealed class TestDispatcher : IUiDispatcher
        {
            private readonly Queue<Action> _queue = new Queue<Action>();
            public void Post(Action action) { _queue.Enqueue(action); }
            public void Drain()
            {
                int remaining = 100;
                while (_queue.Count > 0)
                {
                    Assert.IsTrue(remaining-- > 0, "Unexpected dispatch loop.");
                    _queue.Dequeue()();
                }
            }
        }
    }
}
