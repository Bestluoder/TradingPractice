using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using TradingPractice.Core.Validation;
using TradingPractice.Wpf.Integration;
using TradingPractice.Wpf.ViewModels;

namespace TradingPractice.Tests
{
    [TestClass]
    public class TeachingViewModelTests
    {
        [DataTestMethod]
        [DataRow("en-US", "Buy 10, fill 4, cancel 6", "Completed steps: 1 / 5")]
        [DataRow("zh-TW", "買進10、成交4、取消6", "已完成步驟：1 / 5")]
        [DataRow("ja-JP", "10買い・4約定・6取消", "完了ステップ：1 / 5")]
        public void TeachingPresentation_LocalizesWithoutChangingEvidence(string culture, string goal, string count)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.PartialFillCancel))
            {
                var oldCulture = vm.SelectedCulture;
                try
                {
                    var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                    var progress = vm.TeachingProgress;
                    var notified = new List<string>();
                    vm.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(vm.TeachingGoalText))
                        { Assert.IsTrue(dispatcher.IsDispatching); notified.Add(e.PropertyName); }
                    };
                    vm.SelectedCulture = CultureInfo.GetCultureInfo(culture);
                    vm.TeachingEnabled = true; dispatcher.Drain();
                    Assert.AreEqual(goal, vm.TeachingGoalText);
                    Assert.AreEqual(count, vm.TeachingProgressText);
                    Assert.IsFalse(vm.TeachingNextText.StartsWith("Teaching_", StringComparison.Ordinal));
                    vm.TeachingEnabled = false; dispatcher.Drain();
                    Assert.AreSame(progress, vm.TeachingProgress); Assert.AreSame(order, vm.SelectedOrder);
                    Assert.IsTrue(vm.IsReplayLoaded); Assert.AreEqual(1, env.LoadCount);
                    if (oldCulture.Name != culture) Assert.IsTrue(notified.Count > 0);
                }
                finally { vm.SelectedCulture = oldCulture; dispatcher.Drain(); }
            }
        }

        [TestMethod]
        public void TeachingPresentation_UsesActualResultAndClearsOldRejectionAfterReport()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.PartialFillCancel))
            {
                vm.SelectedCulture = CultureInfo.GetCultureInfo("en-US");
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                env.RejectSubmit = true;
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                StringAssert.Contains(vm.TeachingErrorText, "DENIED");
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                env.RejectSubmit = false;
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual("Command accepted; awaiting the core order report.", vm.TeachingResultText);
                Assert.AreEqual("No current error.", vm.TeachingErrorText);
                Assert.AreEqual(1, vm.TeachingProgress.CompletedStepCount);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                StringAssert.Contains(vm.DisabledActionReasons, "Waiting for the order report.");
                env.Emit(Accepted("TP-1", 1)); env.Emit(Fill("TP-1", 2)); dispatcher.Drain();
                StringAssert.Contains(vm.TeachingResultText, "Filled 4; cancelled 0; unfilled 6; active 6");
                Assert.AreEqual("No current error.", vm.TeachingErrorText);
                env.Emit(new OrderReport("TP-1", "CORE-1", OrderReportKind.Cancelled, OrderStatus.Cancelled,
                    10, 0, 4, 6, null, Time, 3)); dispatcher.Drain();
                StringAssert.Contains(vm.TeachingResultText, "Filled 4; cancelled 6; unfilled 6; active 0");
                var report = vm.TeachingProgress.LastReport;
                vm.TeachingEnabled = false; dispatcher.Drain();
                Assert.AreSame(report, vm.TeachingProgress.LastReport);
                vm.RestartTeachingScenarioCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual("No outcome recorded for this teaching session.", vm.TeachingResultText);
                Assert.AreEqual("Completed steps: 0 / 5", vm.TeachingProgressText);
                Assert.AreEqual(4L, order.FilledQuantity); Assert.AreEqual(6L, order.CancelledQuantity);
            }
        }

        [TestMethod]
        public void TeachingPresentation_ParsingValidationAndDisabledReasonsAreNotParsedFromStatusText()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = new MainWindowViewModel(env, dispatcher))
            {
                vm.SelectedCulture = CultureInfo.GetCultureInfo("en-US");
                vm.SelectedScenario = TutorialScenarioDefinition.ValidDraft; dispatcher.Drain();
                StringAssert.Contains(vm.DisabledActionReasons, "Enter a CSV path.");
                vm.Symbol = "AAPL"; vm.PriceText = "bad"; vm.QuantityText = "10";
                vm.SubmitCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual("Status: Order price format is invalid", vm.TeachingErrorText);
                vm.PriceText = "-1"; vm.SubmitCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual("Status: Order price must be greater than zero", vm.TeachingErrorText);
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                Assert.AreEqual("No current error.", vm.TeachingErrorText);
                vm.StatusMessage = "fabricated rejection";
                Assert.AreEqual("No current error.", vm.TeachingErrorText);
                StringAssert.Contains(vm.DisabledActionReasons, "Load replay before sending.");
                StringAssert.Contains(vm.DisabledActionReasons, "Existing orders prevent reloading.");
                Assert.IsTrue(vm.CancelCommand.CanExecute(null));
                Assert.IsFalse(vm.DisabledActionReasons.Contains("Cancel Selected:"));
            }
        }

        [TestMethod]
        public void TeachingPresentation_AppliedFillSupersedesCancelRejectionWithoutComparingSequenceKinds()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.PartialFillCancel))
            {
                vm.SelectedCulture = CultureInfo.GetCultureInfo("en-US");
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                env.Emit(Accepted("TP-1", 1)); dispatcher.Drain();
                env.RejectCancel = true;
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(2L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                StringAssert.Contains(vm.TeachingErrorText, "CANCEL_DENIED");
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                env.Emit(Fill("TP-1", 2)); dispatcher.Drain();
                Assert.AreEqual("No current error.", vm.TeachingErrorText);
                Assert.AreEqual(2L, vm.TeachingProgress.LastReport.EventSequence);
                Assert.AreEqual(3, vm.TeachingProgress.CompletedStepCount);
                env.Emit(Fill("TP-1", 2)); dispatcher.Drain();
                Assert.AreEqual("No current error.", vm.TeachingErrorText);
                vm.RestartTeachingScenarioCommand.Execute(null);
                vm.PriceText = "bad"; vm.Symbol = "AAPL"; vm.QuantityText = "10";
                vm.SubmitCommand.Execute(null); dispatcher.Drain(); // old-generation parse failure
                Assert.AreEqual("No current error.", vm.TeachingErrorText);
                Assert.AreEqual("Completed steps: 0 / 5", vm.TeachingProgressText);
            }
        }

        [TestMethod]
        public void OptionalScenario_UsesActualValidationAndDraft_NotMessageOrLocalSubmit()
        {
            using (var vm = new MainWindowViewModel())
            {
                Assert.IsNull(vm.SelectedScenario); Assert.IsNull(vm.TeachingProgress);
                Assert.IsFalse(vm.RestartTeachingScenarioCommand.CanExecute(null));
                Assert.AreEqual(3, vm.AvailableScenarios.Count);
                vm.SelectedScenario = TutorialScenarioDefinition.ValidDraft;
                Assert.IsFalse(vm.TeachingEnabled);
                vm.Symbol = "AAPL"; vm.PriceText = "0"; vm.QuantityText = "10";
                vm.SubmitCommand.Execute(null);
                Assert.AreEqual(OrderValidationError.PriceMustBePositive, vm.TeachingProgress.ValidationError);
                Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(0, vm.Orders.Count);
                var error = vm.TeachingProgress;
                vm.StatusMessage = "accepted"; vm.PriceText = "bad"; vm.SubmitCommand.Execute(null);
                Assert.AreSame(error, vm.TeachingProgress); // no invented validator result for parse errors
                Draft(vm);
                Assert.IsTrue(vm.TeachingProgress.IsCompleted);
                Assert.AreEqual(OrderValidationError.None, vm.TeachingProgress.ValidationError);
                vm.SelectedScenario = TutorialScenarioDefinition.SubmitOrder;
                var order = Draft(vm); vm.SelectedOrder = order;
                vm.SendOrderCommand.Execute(null); // legacy local transition is not a core Accepted report
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                Assert.AreEqual(TutorialStepKind.AwaitAcceptance, vm.TeachingProgress.CurrentStep);
            }
        }

        [TestMethod]
        public void CommandSuccessWaitsForAppliedAcceptance_AndRejectionDoesNotComplete()
        {
            var env = new FakeEnvironment(); var dispatcher = new QueueDispatcher();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.SubmitOrder))
            {
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(1L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                Assert.IsTrue(vm.TeachingProgress.LastCommandResult.IsAccepted);
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.AreEqual(1, vm.TeachingProgress.CompletedStepCount);
                var before = vm.TeachingProgress;
                env.Emit(Accepted("TP-1", 1)); Assert.AreSame(before, vm.TeachingProgress);
                dispatcher.Drain();
                Assert.IsTrue(vm.TeachingProgress.IsCompleted); Assert.AreEqual(2, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                vm.RestartTeachingScenarioCommand.Execute(null); dispatcher.Drain();
                order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                env.RejectSubmit = true;
                env.OnSubmit = c => env.Emit(new OrderReport(c.ClientOrderId, null, OrderReportKind.Rejected,
                    OrderStatus.Rejected, 10, 0, 0, 0, null, Time, 2, "DENIED", "test rejection"));
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Rejected, order.Status);
                Assert.AreEqual(OrderReportKind.Rejected, vm.TeachingProgress.LastReport.Kind);
                Assert.AreEqual("DENIED", vm.TeachingProgress.LastCommandResult.ErrorCode);
                Assert.AreEqual(2L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                Assert.AreEqual(1, vm.TeachingProgress.CompletedStepCount); Assert.IsFalse(vm.TeachingProgress.IsCompleted);
            }
        }

        [TestMethod]
        public void RealCsvHiddenTeaching_FollowsTenFourCancelSixAndLaterTick_WithoutManualObservation()
        {
            var env = new MarketReplayLabOfflineTradingEnvironment(); var dispatcher = new QueueDispatcher();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.PartialFillCancel))
            {
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                int notifications = 0;
                vm.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(vm.TeachingProgress) || e.PropertyName == nameof(vm.TeachingEnabled))
                    { Assert.IsTrue(dispatcher.IsDispatching); notifications++; }
                };
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(2, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(1L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                vm.StartReplayCommand.Execute(null); dispatcher.Drain();
                vm.ReplayAdvanceMilliseconds = 0; vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(3, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(4L, vm.TeachingProgress.LastReport.CumulativeFilledQuantity);
                Assert.AreEqual(100m, vm.TeachingProgress.LastReport.LastFillPrice);
                vm.Symbol = "MSFT"; vm.PriceText = "250"; vm.QuantityText = "7";
                var before = vm.TeachingProgress; var time = vm.ReplayVirtualTimeUtc;
                vm.TeachingEnabled = true; dispatcher.Drain();
                vm.TeachingEnabled = false; dispatcher.Drain();
                Assert.AreSame(before, vm.TeachingProgress); Assert.AreSame(order, vm.SelectedOrder);
                Assert.AreEqual(1, vm.Orders.Count); Assert.AreSame(order, vm.Orders[0]);
                Assert.AreEqual("MSFT", vm.Symbol); Assert.AreEqual("250", vm.PriceText); Assert.AreEqual("7", vm.QuantityText);
                Assert.AreEqual(time, vm.ReplayVirtualTimeUtc); Assert.IsTrue(vm.IsReplayStarted);
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(4, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(2L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                Assert.AreEqual(3L, vm.TeachingProgress.LastReport.EventSequence);
                Assert.IsFalse(vm.TeachingProgress.IsCompleted);
                vm.ReplayAdvanceMilliseconds = 1000; vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.IsTrue(vm.TeachingProgress.IsCompleted); Assert.AreEqual(5, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(1, vm.TeachingProgress.LastAdvance.ProcessedTickCount);
                vm.TeachingEnabled = true; dispatcher.Drain();
                Assert.IsTrue(vm.TeachingProgress.IsCompleted); Assert.IsTrue(notifications >= 6);
                Assert.AreEqual(10L, order.Quantity); Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.CancelledQuantity); Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(0L, order.ActiveRemainingQuantity); Assert.IsTrue(vm.IsReplayCompleted);
                Assert.AreEqual(Time.AddSeconds(1), vm.ReplayVirtualTimeUtc);
            }
        }

        [TestMethod]
        public void RestartPreservesTradingStateButIgnoresPreviouslyQueuedDraftAndReport()
        {
            var env = new FakeEnvironment(); var dispatcher = new QueueDispatcher();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.SubmitOrder))
            {
                var generation = vm.TeachingProgress.Generation;
                vm.RestartTeachingScenarioCommand.Execute(null); // queued before draft observation
                var oldOrder = Draft(vm); vm.SelectedOrder = oldOrder;
                dispatcher.Drain();
                Assert.AreNotEqual(generation, vm.TeachingProgress.Generation);
                Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(1, vm.Orders.Count); Assert.AreSame(oldOrder, vm.SelectedOrder);
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(1, env.SubmitCount);
                generation = vm.TeachingProgress.Generation;
                vm.RestartTeachingScenarioCommand.Execute(null);
                env.Emit(Accepted("TP-2", 1)); // captures old generation, reaches UI after restart
                vm.Symbol = "MSFT"; vm.PriceText = "250"; vm.QuantityText = "7";
                dispatcher.Drain();
                Assert.AreNotEqual(generation, vm.TeachingProgress.Generation);
                Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount); Assert.IsNull(vm.TeachingProgress.LastReport);
                Assert.AreEqual(OrderStatus.Submitted, order.Status); // legitimate trading projection is retained
                Assert.AreEqual(2, vm.Orders.Count); Assert.AreSame(order, vm.SelectedOrder);
                Assert.AreEqual("MSFT", vm.Symbol); Assert.AreEqual("250", vm.PriceText); Assert.AreEqual("7", vm.QuantityText);
                Assert.IsTrue(vm.IsReplayLoaded); Assert.AreEqual(1, env.LoadCount);
                Assert.AreEqual(0, env.StartCount); Assert.AreEqual(0, env.CancelCount);
                var third = Draft(vm); vm.SelectedOrder = third; dispatcher.Drain();
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(2L, vm.TeachingProgress.LastCommandResult.CommandSequence); // no command reset
            }
        }

        [TestMethod]
        public void ScenarioChangeAndDisposeIgnoreQueuedEvidenceWithoutCancellingTrade()
        {
            var env = new FakeEnvironment(); var dispatcher = new QueueDispatcher();
            var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.SubmitOrder);
            try
            {
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                var old = vm.TeachingProgress;
                vm.SelectedScenario = TutorialScenarioDefinition.PartialFillCancel;
                vm.SendOrderCommand.Execute(null); // captured before queued scenario change
                env.OnSubmit = c => env.Emit(Accepted(c.ClientOrderId, 1));
                dispatcher.Drain();
                Assert.AreNotEqual(old.Generation, vm.TeachingProgress.Generation);
                Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                Assert.IsNull(vm.TeachingProgress.LastCommandResult); Assert.IsNull(vm.TeachingProgress.LastReport);
                Assert.AreEqual(OrderStatus.Submitted, order.Status); Assert.AreEqual(1, env.SubmitCount);
                old = vm.TeachingProgress;
                vm.TeachingEnabled = true; vm.RestartTeachingScenarioCommand.Execute(null);
                env.Emit(Fill("TP-1", 2)); vm.Dispose(); dispatcher.Drain();
                Assert.AreSame(old, vm.TeachingProgress); Assert.IsFalse(vm.TeachingEnabled);
                Assert.IsFalse(vm.RestartTeachingScenarioCommand.CanExecute(null));
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                Assert.AreEqual(0, env.SubscriberCount);
            }
            finally { vm.Dispose(); }
        }

        [TestMethod]
        public void DuplicateWrongOrUnappliedReportsCannotAdvanceOrNotifyTeaching()
        {
            var env = new FakeEnvironment(); var dispatcher = new QueueDispatcher();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.PartialFillCancel))
            {
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                var before = vm.TeachingProgress;
                env.Emit(Fill("TP-1", 2)); dispatcher.Drain(); // no Accepted yet, Order rejects
                Assert.AreSame(before, vm.TeachingProgress);
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                env.Emit(Accepted("TP-1", 1)); dispatcher.Drain();
                before = vm.TeachingProgress; int notifications = 0;
                vm.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(vm.TeachingProgress)) notifications++; };
                env.Emit(Accepted("TP-1", 1)); env.Emit(Fill("tp-1", 2)); env.Emit(Fill("unknown", 2));
                dispatcher.Drain();
                Assert.AreSame(before, vm.TeachingProgress); Assert.AreEqual(0, notifications);
                env.Emit(Fill("TP-1", 2)); dispatcher.Drain();
                Assert.AreEqual(3, vm.TeachingProgress.CompletedStepCount); Assert.AreEqual(1, notifications);
                before = vm.TeachingProgress;
                env.Emit(Accepted("TP-1", 1)); dispatcher.Drain();
                Assert.AreSame(before, vm.TeachingProgress); Assert.AreEqual(1, notifications);
            }
        }

        [TestMethod]
        public void AdvanceCompletionQueuedAfterRestartCannotReviveOldTeachingProgress()
        {
            var env = new FakeEnvironment(); var dispatcher = new QueueDispatcher();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.PartialFillCancel))
            {
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                env.OnSubmit = c => env.Emit(Accepted(c.ClientOrderId, 1));
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                vm.StartReplayCommand.Execute(null); dispatcher.Drain();
                env.Emit(Fill("TP-1", 2)); dispatcher.Drain();
                env.Emit(new OrderReport("TP-1", "CORE-1", OrderReportKind.Cancelled, OrderStatus.Cancelled,
                    10, 0, 4, 6, null, Time, 3)); dispatcher.Drain();
                Assert.AreEqual(4, vm.TeachingProgress.CompletedStepCount);
                env.OnAdvance = () => vm.RestartTeachingScenarioCommand.Execute(null);
                env.AdvanceResult = new ReplayAdvanceResult(Time.AddSeconds(1), 1, true, 3);
                vm.ReplayAdvanceMilliseconds = 1000; vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount); Assert.IsNull(vm.TeachingProgress.LastAdvance);
                Assert.IsTrue(vm.IsReplayCompleted); Assert.AreEqual(Time.AddSeconds(1), vm.ReplayVirtualTimeUtc);
                Assert.AreEqual(4L, order.FilledQuantity); Assert.AreEqual(6L, order.CancelledQuantity);
            }
        }

        [TestMethod]
        public void ModeLanguageAndSameScenarioSelectionPreserveInputsReplayAndProgress()
        {
            var env = new FakeEnvironment(); var dispatcher = new QueueDispatcher();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.PartialFillCancel))
            {
                var originalCulture = vm.SelectedCulture;
                try
                {
                    var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                    env.OnSubmit = c => env.Emit(Accepted(c.ClientOrderId, 1));
                    vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                    vm.StartReplayCommand.Execute(null); dispatcher.Drain();
                    vm.Symbol = "MSFT"; vm.PriceText = "250"; vm.QuantityText = "7"; vm.SelectedSide = OrderSide.Sell;
                    vm.ReplayAdvanceMilliseconds = 1000; dispatcher.Drain();
                    var progress = vm.TeachingProgress; string path = vm.ReplayCsvPath;
                    vm.TeachingEnabled = true; vm.SelectedCulture = CultureInfo.GetCultureInfo("zh-TW"); dispatcher.Drain();
                    vm.TeachingEnabled = false; vm.SelectedCulture = CultureInfo.GetCultureInfo("ja-JP"); dispatcher.Drain();
                    vm.SelectedScenario = TutorialScenarioDefinition.PartialFillCancel; dispatcher.Drain();
                    Assert.AreSame(progress, vm.TeachingProgress); Assert.AreSame(order, vm.SelectedOrder);
                    Assert.AreEqual(1, vm.Orders.Count); Assert.AreEqual("MSFT", vm.Symbol);
                    Assert.AreEqual("250", vm.PriceText); Assert.AreEqual("7", vm.QuantityText);
                    Assert.AreEqual(OrderSide.Sell, vm.SelectedSide); Assert.AreEqual(path, vm.ReplayCsvPath);
                    Assert.AreEqual(1000d, vm.ReplayAdvanceMilliseconds); Assert.IsTrue(vm.IsReplayStarted);
                    Assert.IsTrue(vm.AdvanceReplayCommand.CanExecute(null)); Assert.AreEqual(1, env.StartCount);
                    Assert.AreEqual(1, env.LoadCount); Assert.AreEqual(1, env.SubmitCount);
                    vm.SelectedScenario = null; dispatcher.Drain();
                    Assert.IsNull(vm.TeachingProgress); Assert.IsFalse(vm.RestartTeachingScenarioCommand.CanExecute(null));
                    Assert.AreEqual(OrderStatus.Submitted, order.Status); Assert.IsTrue(vm.IsReplayStarted);
                }
                finally { vm.SelectedCulture = originalCulture; }
            }
        }

        [TestMethod]
        public void RestartRequestedInsideAppliedOrderNotificationDoesNotRetainOldCommandResult()
        {
            var env = new FakeEnvironment(); var dispatcher = new QueueDispatcher();
            using (var vm = Loaded(env, dispatcher, TutorialScenarioDefinition.SubmitOrder))
            {
                var order = Draft(vm); vm.SelectedOrder = order; dispatcher.Drain();
                var generation = vm.TeachingProgress.Generation;
                order.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(Order.Status) && order.Status == OrderStatus.Submitted)
                        vm.RestartTeachingScenarioCommand.Execute(null);
                };
                env.OnSubmit = c => env.Emit(Accepted(c.ClientOrderId, 1));
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreNotEqual(generation, vm.TeachingProgress.Generation);
                Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                Assert.IsNull(vm.TeachingProgress.LastCommandResult); Assert.IsNull(vm.TeachingProgress.LastReport);
                Assert.AreEqual(OrderStatus.Submitted, order.Status); Assert.AreEqual(1, env.SubmitCount);
                Assert.IsTrue(vm.StartReplayCommand.CanExecute(null));
            }
        }

        private static readonly DateTimeOffset Time = new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);
        private static OrderReport Accepted(string id, long seq) => new OrderReport(id, "CORE-1", OrderReportKind.Accepted,
            OrderStatus.Submitted, 10, 0, 0, 0, null, Time, seq);
        private static OrderReport Fill(string id, long seq) => new OrderReport(id, "CORE-1", OrderReportKind.Fill,
            OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m, Time, seq);
        private static MainWindowViewModel Loaded(IOfflineTradingEnvironment env, QueueDispatcher dispatcher, TutorialScenarioDefinition scenario)
        {
            var vm = new MainWindowViewModel(env, dispatcher);
            vm.SelectedScenario = scenario;
            vm.ReplayCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv");
            vm.LoadReplayCommand.Execute(null); dispatcher.Drain();
            Assert.IsTrue(vm.IsReplayLoaded); return vm;
        }
        private static Order Draft(MainWindowViewModel vm)
        {
            vm.Symbol = "AAPL"; vm.SelectedSide = OrderSide.Buy; vm.PriceText = "100"; vm.QuantityText = "10";
            vm.SubmitCommand.Execute(null); return vm.Orders.Last();
        }
        private sealed class QueueDispatcher : IUiDispatcher
        {
            private readonly Queue<Action> actions = new Queue<Action>();
            public bool IsDispatching { get; private set; }
            public void Post(Action action) { actions.Enqueue(action); }
            public void Drain()
            {
                IsDispatching = true;
                try { int limit = 100; while (actions.Count > 0) { Assert.IsTrue(limit-- > 0); actions.Dequeue()(); } }
                finally { IsDispatching = false; }
            }
        }
        private sealed class FakeEnvironment : IOfflineTradingEnvironment
        {
            private EventHandler<OrderReportEventArgs> reports;
            public event EventHandler<OrderReportEventArgs> OrderReported { add { reports += value; } remove { reports -= value; } }
            public int SubscriberCount => reports?.GetInvocationList().Length ?? 0;
            public int LoadCount, StartCount, SubmitCount, CancelCount;
            public bool RejectSubmit;
            public bool RejectCancel;
            public Action<SubmitLimitOrderCommand> OnSubmit;
            public Action OnAdvance;
            public ReplayAdvanceResult AdvanceResult = new ReplayAdvanceResult(Time, 0, false, 0);
            public void Emit(OrderReport report) { reports?.Invoke(this, new OrderReportEventArgs(report)); }
            public void LoadReplay(string path) { LoadCount++; }
            public void StartReplay() { StartCount++; }
            public ReplayAdvanceResult Advance(TimeSpan elapsed) { OnAdvance?.Invoke(); return AdvanceResult; }
            public OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command)
            {
                SubmitCount++; OnSubmit?.Invoke(command);
                return new OrderCommandResult(command.ClientOrderId, RejectSubmit ? null : "CORE-1", !RejectSubmit,
                    command.CommandSequence, RejectSubmit ? "DENIED" : null, RejectSubmit ? "test rejection" : null);
            }
            public OrderCommandResult CancelOrder(CancelOrderCommand command)
            {
                CancelCount++;
                return new OrderCommandResult(command.ClientOrderId, command.CoreOrderId, !RejectCancel, command.CommandSequence,
                    RejectCancel ? "CANCEL_DENIED" : null, RejectCancel ? "test cancellation rejection" : null);
            }
        }
    }
}
