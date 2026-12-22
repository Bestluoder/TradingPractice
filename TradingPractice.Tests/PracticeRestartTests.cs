using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.Integration;
using TradingPractice.Wpf.ViewModels;

namespace TradingPractice.Tests
{
    [TestClass]
    public class PracticeRestartTests
    {
        private static readonly DateTimeOffset Time = new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);

        [TestMethod]
        public void RealPartialFill_RestartCommitsFreshSessionThenRepeatsTenFourCancelSix()
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
            {
                var culture = vm.SelectedCulture;
                try
                {
                    var first = Draft(vm, dispatcher);
                    SendAndStart(vm, dispatcher);
                    vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(4L, first.FilledQuantity); Assert.AreEqual(3, vm.TeachingProgress.CompletedStepCount);
                    var generation = vm.TeachingProgress.Generation;
                    vm.SelectedCulture = CultureInfo.GetCultureInfo("ja-JP"); vm.TeachingEnabled = true;
                    vm.Symbol = "MSFT"; vm.PriceText = "250"; vm.QuantityText = "7"; vm.SelectedSide = OrderSide.Sell;
                    vm.ReplayAdvanceMilliseconds = 1000; dispatcher.Drain();
                    string path = vm.ReplayCsvPath;
                    bool resetObserved = false;
                    vm.Orders.CollectionChanged += (s, e) =>
                    {
                        if (e.Action != System.Collections.Specialized.NotifyCollectionChangedAction.Reset) return;
                        Assert.IsTrue(dispatcher.IsDispatching); resetObserved = true;
                        AssertFresh(vm); Assert.IsFalse(vm.RestartPracticeCommand.CanExecute(null));
                        vm.SubmitCommand.Execute(null); vm.SendOrderCommand.Execute(null);
                        vm.RestartPracticeCommand.Execute(null); // commit notification must not re-enter
                        vm.ReplayAdvanceMilliseconds = 1000; // commit notification must not enqueue new-session input
                    };
                    vm.RestartPracticeCommand.Execute(null);
                    Assert.AreSame(first, vm.Orders[0]); dispatcher.Drain();
                    Assert.IsTrue(resetObserved); AssertFresh(vm);
                    Assert.AreNotEqual(generation, vm.TeachingProgress.Generation);
                    Assert.AreEqual("ja-JP", vm.SelectedCulture.Name); Assert.IsTrue(vm.TeachingEnabled);
                    Assert.AreSame(TutorialScenarioDefinition.PartialFillCancel, vm.SelectedScenario);
                    Assert.AreEqual(path, vm.ReplayCsvPath);
                    var second = Draft(vm, dispatcher);
                    Assert.AreEqual(1, second.OrderId); Assert.AreEqual("TP-1", second.ClientOrderId);
                    SendAndStart(vm, dispatcher);
                    Assert.AreEqual(1L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                    Assert.AreEqual(1L, second.LastAppliedEventSequence);
                    vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(4L, second.FilledQuantity); Assert.AreEqual(100m, second.LastFillPrice);
                    vm.CancelCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(2L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                    vm.ReplayAdvanceMilliseconds = 1000; dispatcher.Drain();
                    vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(10L, second.Quantity); Assert.AreEqual(4L, second.FilledQuantity);
                    Assert.AreEqual(6L, second.CancelledQuantity); Assert.AreEqual(6L, second.UnfilledQuantity);
                    Assert.AreEqual(0L, second.ActiveRemainingQuantity); Assert.AreEqual(3L, second.LastAppliedEventSequence);
                    Assert.IsTrue(vm.TeachingProgress.IsCompleted); Assert.IsTrue(vm.IsReplayCompleted);
                    Assert.AreEqual(Time.AddSeconds(1), vm.ReplayVirtualTimeUtc);
                    Assert.AreEqual(4L, first.FilledQuantity); // detached old projection was not rewritten
                }
                finally { vm.SelectedCulture = culture; dispatcher.Drain(); }
            }
        }

        [TestMethod]
        public void FailedRestart_PreservesPendingCancellationAndAllOldEvidence()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                var order = Draft(vm, dispatcher); SendAndStart(vm, dispatcher);
                env.Emit(Fill()); dispatcher.Drain();
                vm.CancelCommand.Execute(null); dispatcher.Drain(); // result success, no cancellation report yet
                var reportSink = env.CaptureReports(); var progress = vm.TeachingProgress;
                vm.Symbol = "MSFT"; vm.PriceText = "250"; vm.QuantityText = "7"; vm.SelectedSide = OrderSide.Sell;
                vm.ReplayAdvanceMilliseconds = 1000; dispatcher.Drain();
                string status = vm.StatusMessage; string replayError = vm.ReplayErrorMessage;
                var time = vm.ReplayVirtualTimeUtc;
                env.LoadError = new IOException("fixture unavailable");
                vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreSame(order, vm.Orders[0]); Assert.AreSame(order, vm.SelectedOrder);
                Assert.AreSame(progress, vm.TeachingProgress); Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual("MSFT", vm.Symbol); Assert.AreEqual("250", vm.PriceText); Assert.AreEqual("7", vm.QuantityText);
                Assert.AreEqual(OrderSide.Sell, vm.SelectedSide); Assert.AreEqual(1000d, vm.ReplayAdvanceMilliseconds);
                Assert.AreEqual(time, vm.ReplayVirtualTimeUtc); Assert.IsTrue(vm.IsReplayStarted);
                Assert.AreEqual(status, vm.StatusMessage); Assert.AreEqual(replayError, vm.ReplayErrorMessage);
                Assert.AreEqual("fixture unavailable", vm.PracticeRestartErrorMessage);
                Assert.IsFalse(vm.CancelCommand.CanExecute(null)); // pending cancellation is preserved
                reportSink(Cancelled()); dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Cancelled, order.Status); Assert.AreEqual(4, vm.TeachingProgress.CompletedStepCount);
            }
        }

        [TestMethod]
        public void QueuedAndCapturedOldReportsAndResults_CannotAcceptReusedClientId()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Draft(vm, dispatcher); var oldSink = env.CaptureReports();
                env.OnSubmit = () => vm.RestartPracticeCommand.Execute(null);
                vm.SendOrderCommand.Execute(null);
                dispatcher.RunOne(); // queues restart, old Accepted and command result
                dispatcher.RunOne(); // restart commits before those continuations
                AssertFresh(vm);
                vm.Symbol = "AAPL"; vm.PriceText = "100"; vm.QuantityText = "10";
                vm.SubmitCommand.Execute(null); // synchronous draft reuses TP-1 before queued old Accepted
                var next = vm.Orders[0]; vm.SelectedOrder = next;
                dispatcher.Drain();
                oldSink(Accepted()); oldSink(Fill()); dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Pending, next.Status); Assert.IsNull(next.CoreOrderId);
                Assert.AreEqual(0L, next.FilledQuantity); Assert.AreEqual(0L, next.LastAppliedEventSequence);
                Assert.AreEqual(1, vm.TeachingProgress.CompletedStepCount);
                Assert.IsNull(vm.TeachingProgress.LastReport); Assert.IsNull(vm.TeachingProgress.LastCommandResult);
                env.OnSubmit = null;
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Submitted, next.Status);
                Assert.AreEqual(1L, env.Submits[1].CommandSequence);
                Assert.AreEqual(2, vm.TeachingProgress.CompletedStepCount);
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void OldAdvanceCompletionOrFailure_CannotOverwriteFreshReplay(bool fail)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Draft(vm, dispatcher); SendAndStart(vm, dispatcher);
                env.OnAdvance = () => vm.RestartPracticeCommand.Execute(null);
                env.AdvanceError = fail ? new InvalidOperationException("old advance failed") : null;
                vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                AssertFresh(vm); Assert.AreEqual(string.Empty, vm.ReplayErrorMessage);
                Assert.AreEqual(string.Empty, vm.PracticeRestartErrorMessage);
                Assert.AreEqual(2, env.Loads.Count); Assert.IsFalse(env.WasReentered);
            }
        }

        [TestMethod]
        public void RestartDiscardsQueuedCommandsAndElapsedInput_DoubleClickAndDisposeAreSafe()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            var vm = Create(env, dispatcher);
            try
            {
                Draft(vm, dispatcher);
                vm.RestartPracticeCommand.Execute(null); vm.RestartPracticeCommand.Execute(null);
                vm.SendOrderCommand.Execute(null); vm.CancelCommand.Execute(null);
                vm.StartReplayCommand.Execute(null); vm.AdvanceReplayCommand.Execute(null);
                vm.ReplayAdvanceMilliseconds = 1000;
                dispatcher.Drain(); AssertFresh(vm);
                Assert.AreEqual(2, env.Loads.Count); Assert.AreEqual(0, env.Submits.Count);
                Assert.AreEqual(0, env.Cancels.Count); Assert.AreEqual(0, env.StartCount);
                vm.RestartPracticeCommand.Execute(null); vm.Dispose(); dispatcher.Drain();
                Assert.AreEqual(2, env.Loads.Count); Assert.AreEqual(0, env.SubscriberCount);
                Assert.IsFalse(vm.RestartPracticeCommand.CanExecute(null));
            }
            finally { vm.Dispose(); }
        }

        [TestMethod]
        public void RestartRequiresEnvironmentAndPath_RealLoadFailureDoesNotLosePartialFill()
        {
            using (var local = new MainWindowViewModel())
                Assert.IsFalse(local.RestartPracticeCommand.CanExecute(null));
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
            {
                var order = Draft(vm, dispatcher); SendAndStart(vm, dispatcher);
                vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                var progress = vm.TeachingProgress;
                vm.ReplayCsvPath = " "; dispatcher.Drain();
                Assert.IsFalse(vm.RestartPracticeCommand.CanExecute(null));
                vm.ReplayCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "missing-restart-fixture.csv");
                dispatcher.Drain(); vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreSame(progress, vm.TeachingProgress); Assert.AreSame(order, vm.SelectedOrder);
                Assert.AreEqual(4L, order.FilledQuantity); Assert.IsTrue(vm.IsReplayStarted);
                Assert.IsFalse(string.IsNullOrWhiteSpace(vm.PracticeRestartErrorMessage));
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(6L, order.CancelledQuantity); Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            }
        }

        [TestMethod]
        public void ReadyNotificationAfterRestart_NewDraftUsesNewTeachingGeneration()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Draft(vm, dispatcher);
                bool created = false;
                vm.RestartPracticeCommand.CanExecuteChanged += (s, e) =>
                {
                    if (created || !vm.RestartPracticeCommand.CanExecute(null) || vm.Orders.Count != 0) return;
                    created = true;
                    vm.Symbol = "AAPL"; vm.PriceText = "100"; vm.QuantityText = "10";
                    vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[0];
                };
                vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.IsTrue(created); Assert.AreEqual(1, vm.Orders.Count);
                Assert.AreEqual("TP-1", vm.Orders[0].ClientOrderId);
                Assert.AreEqual(1, vm.TeachingProgress.CompletedStepCount);
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void OldCancellationRejectionOrException_DoesNotOverwriteRestartStatus(bool throws)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                vm.SelectedCulture = CultureInfo.GetCultureInfo("en-US");
                Draft(vm, dispatcher); SendAndStart(vm, dispatcher);
                env.OnCancel = () => vm.RestartPracticeCommand.Execute(null);
                env.RejectCancel = true;
                env.CancelError = throws ? new InvalidOperationException("old cancellation error") : null;
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                AssertFresh(vm);
                Assert.AreEqual("Practice restarted; replay loaded, no orders submitted.", vm.StatusMessage);
                Assert.AreEqual(string.Empty, vm.PracticeRestartErrorMessage);
                Assert.IsFalse(env.WasReentered);
            }
        }

        private static MainWindowViewModel Create(IOfflineTradingEnvironment environment, QueueDispatcher dispatcher)
        {
            var vm = new MainWindowViewModel(environment, dispatcher);
            vm.SelectedScenario = TutorialScenarioDefinition.PartialFillCancel;
            vm.ReplayCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv");
            vm.LoadReplayCommand.Execute(null); dispatcher.Drain(); return vm;
        }
        private static Order Draft(MainWindowViewModel vm, QueueDispatcher dispatcher)
        {
            vm.Symbol = "AAPL"; vm.PriceText = "100"; vm.QuantityText = "10"; vm.SelectedSide = OrderSide.Buy;
            vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[vm.Orders.Count - 1]; dispatcher.Drain();
            return vm.SelectedOrder;
        }
        private static void SendAndStart(MainWindowViewModel vm, QueueDispatcher dispatcher)
        {
            vm.SendOrderCommand.Execute(null); dispatcher.Drain(); vm.StartReplayCommand.Execute(null); dispatcher.Drain();
        }
        private static void AssertFresh(MainWindowViewModel vm)
        {
            Assert.AreEqual(0, vm.Orders.Count); Assert.IsNull(vm.SelectedOrder);
            Assert.IsTrue(vm.IsReplayLoaded); Assert.IsFalse(vm.IsReplayStarted); Assert.IsFalse(vm.IsReplayCompleted);
            Assert.IsNull(vm.ReplayVirtualTimeUtc); Assert.AreEqual(0d, vm.ReplayAdvanceMilliseconds);
            Assert.AreEqual(string.Empty, vm.Symbol); Assert.AreEqual("0", vm.PriceText); Assert.AreEqual("0", vm.QuantityText);
            Assert.AreEqual(OrderSide.Buy, vm.SelectedSide); Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
            Assert.IsNull(vm.TeachingProgress.LastCommandResult); Assert.IsNull(vm.TeachingProgress.LastReport);
            Assert.IsFalse(vm.SendOrderCommand.CanExecute(null)); Assert.IsFalse(vm.StartReplayCommand.CanExecute(null));
            Assert.IsFalse(vm.AdvanceReplayCommand.CanExecute(null));
        }
        private static OrderReport Accepted() => new OrderReport("TP-1", "CORE-1", OrderReportKind.Accepted,
            OrderStatus.Submitted, 10, 0, 0, 0, null, Time, 1);
        private static OrderReport Fill() => new OrderReport("TP-1", "CORE-1", OrderReportKind.Fill,
            OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m, Time, 2);
        private static OrderReport Cancelled() => new OrderReport("TP-1", "CORE-1", OrderReportKind.Cancelled,
            OrderStatus.Cancelled, 10, 0, 4, 6, null, Time, 3);
        private sealed class QueueDispatcher : IUiDispatcher
        {
            private readonly Queue<Action> actions = new Queue<Action>();
            public bool IsDispatching { get; private set; }
            public void Post(Action action) { actions.Enqueue(action); }
            public void RunOne()
            {
                IsDispatching = true;
                try { actions.Dequeue()(); } finally { IsDispatching = false; }
            }
            public void Drain()
            {
                int remaining = 300;
                while (actions.Count > 0) { Assert.IsTrue(remaining-- > 0); RunOne(); }
            }
        }
        private sealed class FakeEnvironment : IOfflineTradingEnvironment
        {
            private EventHandler<OrderReportEventArgs> reports;
            public event EventHandler<OrderReportEventArgs> OrderReported { add { reports += value; } remove { reports -= value; } }
            public int SubscriberCount => reports?.GetInvocationList().Length ?? 0;
            public readonly List<string> Loads = new List<string>();
            public readonly List<SubmitLimitOrderCommand> Submits = new List<SubmitLimitOrderCommand>();
            public readonly List<CancelOrderCommand> Cancels = new List<CancelOrderCommand>();
            public Action OnSubmit, OnAdvance, OnCancel;
            public Exception LoadError, AdvanceError, CancelError;
            public bool RejectCancel;
            public int StartCount;
            public bool WasReentered;
            private bool inCall;
            public Action<OrderReport> CaptureReports()
            {
                var captured = reports;
                return report => captured?.Invoke(this, new OrderReportEventArgs(report));
            }
            public void Emit(OrderReport report) { reports?.Invoke(this, new OrderReportEventArgs(report)); }
            public void LoadReplay(string path)
            { WasReentered |= inCall; Loads.Add(path); if (LoadError != null) throw LoadError; }
            public void StartReplay() { WasReentered |= inCall; StartCount++; }
            public OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command)
            {
                WasReentered |= inCall; inCall = true;
                try { Submits.Add(command); OnSubmit?.Invoke(); Emit(Accepted());
                    return new OrderCommandResult(command.ClientOrderId, "CORE-1", true, command.CommandSequence); }
                finally { inCall = false; }
            }
            public OrderCommandResult CancelOrder(CancelOrderCommand command)
            {
                WasReentered |= inCall; inCall = true;
                try
                {
                    Cancels.Add(command); OnCancel?.Invoke(); if (CancelError != null) throw CancelError;
                    return new OrderCommandResult(command.ClientOrderId, command.CoreOrderId, !RejectCancel, command.CommandSequence,
                        RejectCancel ? "OLD_CANCEL_DENIED" : null, RejectCancel ? "old cancellation rejected" : null);
                }
                finally { inCall = false; }
            }
            public ReplayAdvanceResult Advance(TimeSpan elapsed)
            {
                WasReentered |= inCall; inCall = true;
                try { OnAdvance?.Invoke(); if (AdvanceError != null) throw AdvanceError;
                    return new ReplayAdvanceResult(Time.AddSeconds(1), 1, true, 2); }
                finally { inCall = false; }
            }
        }
    }
}
