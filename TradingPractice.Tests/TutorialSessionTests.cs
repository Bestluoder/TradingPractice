using System;
using System.Collections.Generic;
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
    public class TutorialSessionTests
    {
        [TestMethod]
        public void ActualValidatorErrorThenViewModelDraftCompletesOnlyValidDraftStep()
        {
            var session = new TutorialSession(TutorialScenarioDefinition.ValidDraft);
            var generation = session.Generation;
            var request = new SubmitOrderRequest { Symbol = "AAPL", Side = OrderSide.Buy, Price = 0m, Quantity = 10 };
            var error = new OrderValidator().Validate(request);
            Assert.AreEqual(OrderValidationError.PriceMustBePositive, error);
            Assert.IsTrue(session.ObserveDraft(generation, error, null));
            Assert.AreEqual(0, session.Progress.CompletedStepCount);
            Assert.AreEqual(OrderValidationError.PriceMustBePositive, session.Progress.ValidationError);
            var previous = session.Progress;
            Assert.IsFalse(session.ObserveDraft(generation, error, null)); Assert.AreSame(previous, session.Progress);
            using (var vm = new MainWindowViewModel())
            {
                var order = Draft(vm);
                request.Price = 100m;
                Assert.IsTrue(session.ObserveDraft(generation, new OrderValidator().Validate(request), order));
                Assert.IsTrue(session.Progress.IsCompleted); Assert.AreEqual(1, session.Progress.CompletedStepCount);
                Assert.AreEqual(OrderValidationError.None, session.Progress.ValidationError);
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.AreEqual(OrderValidationError.PriceMustBePositive, previous.ValidationError);
                Assert.IsFalse(session.ObserveDraft(generation, OrderValidationError.None, order));
            }
        }

        [TestMethod]
        public void RealViewModelAdapterReportsAdvanceEachTeachingStepAndRequireLaterProcessedTick()
        {
            var session = new TutorialSession(TutorialScenarioDefinition.PartialFillCancel);
            var generation = session.Generation;
            var observed = new ObservedEnvironment(); var queue = new QueueDispatcher();
            using (var vm = new MainWindowViewModel(observed, queue))
            {
                vm.ReplayCsvPath = Sample; vm.LoadReplayCommand.Execute(null); queue.Drain();
                var order = Draft(vm); vm.SelectedOrder = order;
                Assert.IsTrue(session.ObserveDraft(generation, OrderValidationError.None, order));
                Assert.AreEqual(TutorialStepKind.AwaitAcceptance, session.Progress.CurrentStep);
                vm.SendOrderCommand.Execute(null); queue.Drain();
                Assert.IsTrue(session.ObserveCommandResult(generation, observed.Results[0]));
                Assert.AreEqual(1L, session.Progress.LastCommandResult.CommandSequence);
                Assert.AreEqual(TutorialStepKind.AwaitAcceptance, session.Progress.CurrentStep);
                Assert.IsTrue(session.ObserveReport(generation, observed.Reports[0], order));
                Assert.AreEqual(TutorialStepKind.AwaitPartialFill, session.Progress.CurrentStep);
                vm.StartReplayCommand.Execute(null); queue.Drain();
                vm.ReplayAdvanceMilliseconds = 0; vm.AdvanceReplayCommand.Execute(null); queue.Drain();
                Assert.IsTrue(session.ObserveReport(generation, observed.Reports[1], order));
                Assert.AreEqual(4L, session.Progress.LastReport.CumulativeFilledQuantity);
                Assert.AreEqual(TutorialStepKind.AwaitCancellation, session.Progress.CurrentStep);
                var before = session.Progress;
                Assert.IsFalse(session.ObserveReport(generation, observed.Reports[1], order)); Assert.AreSame(before, session.Progress);
                vm.CancelCommand.Execute(null); queue.Drain();
                session.ObserveCommandResult(generation, observed.Results[1]);
                Assert.AreEqual(2L, session.Progress.LastCommandResult.CommandSequence);
                Assert.IsTrue(session.ObserveReport(generation, observed.Reports[2], order));
                Assert.AreEqual(TutorialStepKind.AwaitPostCancellationTick, session.Progress.CurrentStep);
                Assert.AreEqual(6L, session.Progress.LastReport.UnfilledQuantity);
                Assert.AreEqual(0L, session.Progress.LastReport.ActiveRemainingQuantity);
                Assert.IsFalse(session.ObserveAdvance(generation, observed.Advances[0], order));
                var time = observed.Reports[2].VirtualTimeUtc.Value;
                Assert.IsFalse(session.ObserveAdvance(generation, new ReplayAdvanceResult(time.AddSeconds(1), 0, true, 3), order));
                Assert.IsFalse(session.Progress.IsCompleted);
                vm.ReplayAdvanceMilliseconds = 1000; vm.AdvanceReplayCommand.Execute(null); queue.Drain();
                Assert.IsTrue(session.ObserveAdvance(generation, observed.Advances[1], order));
                Assert.AreEqual(1, session.Progress.LastAdvance.ProcessedTickCount);
                Assert.AreEqual(5, session.Progress.CompletedStepCount); Assert.IsTrue(session.Progress.IsCompleted);
                Assert.AreEqual(3, observed.Reports.Count); Assert.AreEqual(3L, session.Progress.LastReport.EventSequence);
                Assert.AreEqual(10L, order.Quantity); Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.CancelledQuantity); Assert.AreEqual(6L, order.UnfilledQuantity); Assert.AreEqual(0L, order.ActiveRemainingQuantity);
                before = session.Progress;
                Assert.IsFalse(session.ObserveAdvance(generation, observed.Advances[1], order)); Assert.AreSame(before, session.Progress);
            }
        }

        [TestMethod]
        public void ActualEnvironmentRejectionDoesNotPretendAcceptedAndRetryNeedsNewDraft()
        {
            var environment = new ObservedEnvironment();
            var session = new TutorialSession(TutorialScenarioDefinition.SubmitOrder);
            using (var vm = new MainWindowViewModel())
            {
                var order = Draft(vm); var generation = session.Generation;
                session.ObserveDraft(generation, OrderValidationError.None, order);
                // Direct environment boundary: normal UI prevents submission before Load.
                var result = environment.SubmitLimitOrder(Command(order, 1));
                Assert.IsFalse(result.IsAccepted); session.ObserveCommandResult(generation, result);
                Assert.AreEqual(1, session.Progress.CompletedStepCount);
                Assert.IsTrue(order.TryApplyReport(environment.Reports[0]));
                session.ObserveReport(generation, environment.Reports[0], order);
                Assert.AreEqual(OrderReportKind.Rejected, session.Progress.LastReport.Kind);
                Assert.IsFalse(session.Progress.IsCompleted);
                environment.LoadReplay(Sample);
                // A new replay must also start a new tutorial generation, because report sequences reset.
                generation = session.Restart(); order = Draft(vm);
                session.ObserveDraft(generation, OrderValidationError.None, order);
                result = environment.SubmitLimitOrder(Command(order, 2));
                session.ObserveCommandResult(generation, result);
                Assert.IsFalse(session.Progress.IsCompleted);
                var accepted = environment.Reports.Last(); Assert.IsTrue(order.TryApplyReport(accepted));
                Assert.IsTrue(session.ObserveReport(generation, accepted, order));
                Assert.IsTrue(session.Progress.IsCompleted); Assert.AreEqual(2, session.Progress.CompletedStepCount);
            }
        }

        [TestMethod]
        public void RestartRejectsQueuedOldGenerationEvenWhenClientIdAndReportSequenceAreReused()
        {
            var environment = new ObservedEnvironment(); var session = new TutorialSession(TutorialScenarioDefinition.SubmitOrder);
            using (var oldVm = new MainWindowViewModel())
            using (var newVm = new MainWindowViewModel())
            {
                environment.LoadReplay(Sample); var oldOrder = Draft(oldVm); var oldGeneration = session.Generation;
                session.ObserveDraft(oldGeneration, OrderValidationError.None, oldOrder);
                var oldResult = environment.SubmitLimitOrder(Command(oldOrder, 1)); var oldReport = environment.Reports[0];
                Assert.IsTrue(oldOrder.TryApplyReport(oldReport));
                var generation = session.Restart(); Assert.AreNotEqual(oldGeneration, generation);
                var before = session.Progress;
                Assert.IsFalse(session.ObserveDraft(oldGeneration, OrderValidationError.PriceMustBePositive, null));
                Assert.IsFalse(session.ObserveCommandResult(oldGeneration, oldResult));
                Assert.IsFalse(session.ObserveReport(oldGeneration, oldReport, oldOrder));
                Assert.IsFalse(session.ObserveAdvance(oldGeneration, new ReplayAdvanceResult(oldReport.VirtualTimeUtc, 1, true, 1), oldOrder));
                Assert.AreSame(before, session.Progress);
                environment.LoadReplay(Sample); var newOrder = Draft(newVm);
                Assert.AreEqual("TP-1", newOrder.ClientOrderId);
                session.ObserveDraft(generation, OrderValidationError.None, newOrder);
                environment.SubmitLimitOrder(Command(newOrder, 1)); var report = environment.Reports.Last();
                Assert.AreEqual(1L, report.EventSequence);
                Assert.IsFalse(session.ObserveReport(generation, report, newOrder)); // not yet applied
                Assert.IsTrue(newOrder.TryApplyReport(report)); Assert.IsTrue(session.ObserveReport(generation, report, newOrder));
                Assert.IsTrue(session.Progress.IsCompleted);
            }
        }

        [TestMethod]
        public void DefinitionsAndProgressAreImmutableAndWrongOrderOrUnappliedReportsDoNotAdvance()
        {
            Assert.AreEqual(3, TutorialScenarioDefinition.All.Count);
            Assert.ThrowsException<NotSupportedException>(() => ((IList<TutorialStepKind>)TutorialScenarioDefinition.PartialFillCancel.Steps).Clear());
            var session = new TutorialSession(TutorialScenarioDefinition.PartialFillCancel); var generation = session.Generation;
            using (var vm = new MainWindowViewModel())
            {
                var order = Draft(vm); order.Quantity = 11;
                Assert.IsFalse(session.ObserveDraft(generation, OrderValidationError.None, order));
                order.Quantity = 10; session.ObserveDraft(generation, OrderValidationError.None, order);
                var report = new OrderReport("TP-1", "TP-1", OrderReportKind.Accepted, OrderStatus.Submitted, 10, 0, 0, 0, null, null, 1);
                var before = session.Progress;
                Assert.IsFalse(session.ObserveReport(generation, report, order)); Assert.AreSame(before, session.Progress);
                Assert.IsTrue(order.TryApplyReport(report)); session.ObserveReport(generation, report, order);
                before = session.Progress;
                Assert.IsFalse(session.ObserveReport(generation, report, order)); Assert.AreSame(before, session.Progress);
                var wrong = new OrderCommandResult("tp-1", "TP-1", true, 1);
                Assert.IsFalse(session.ObserveCommandResult(generation, wrong)); Assert.AreSame(before, session.Progress);
                Assert.IsFalse(session.ObserveReport(generation, report, Draft(vm)));
                Assert.IsFalse(session.Progress.IsCompleted);
            }
        }

        [TestMethod]
        public void AppliedButOutOfOrderOrMismatchedEvidenceLeavesProgressUnchanged()
        {
            var session = new TutorialSession(TutorialScenarioDefinition.PartialFillCancel);
            var generation = session.Generation;
            var time = new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);
            using (var vm = new MainWindowViewModel())
            {
                var order = Draft(vm);
                session.ObserveDraft(generation, OrderValidationError.None, order);
                var accepted = new OrderReport("TP-1", "TP-1", OrderReportKind.Accepted,
                    OrderStatus.Submitted, 10, 0, 0, 0, null, time, 1);
                Assert.IsTrue(order.TryApplyReport(accepted));
                Assert.IsTrue(session.ObserveReport(generation, accepted, order));
                var before = session.Progress;
                // These DTOs are legal snapshots in isolation, but not evidence for this ordered scenario.
                var invalid = new[]
                {
                    new OrderReport("tp-1", "TP-1", OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m, time, 2),
                    new OrderReport("TP-1", "OTHER", OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m, time, 2),
                    new OrderReport("TP-1", "TP-1", OrderReportKind.Fill, OrderStatus.PartiallyFilled, 11, 4, 4, 0, 100m, time, 2),
                    new OrderReport("TP-1", "TP-1", OrderReportKind.Fill, OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m, time.AddSeconds(-1), 2),
                    new OrderReport("TP-1", "TP-1", OrderReportKind.Cancelled, OrderStatus.Cancelled, 10, 0, 4, 6, null, time, 3),
                    new OrderReport("TP-1", "TP-1", OrderReportKind.Accepted, OrderStatus.Submitted, 10, 0, 0, 0, null, time, 2)
                };
                foreach (var report in invalid)
                {
                    var projection = new Order { OrderId = 1, Symbol = "AAPL", Side = OrderSide.Buy, Price = 100m, Quantity = report.OriginalQuantity };
                    var initial = new OrderReport("TP-1", report.CoreOrderId, OrderReportKind.Accepted,
                        OrderStatus.Submitted, report.OriginalQuantity, 0, 0, 0, null, time, 1);
                    Assert.IsTrue(projection.TryApplyReport(initial));
                    // Wrong case is already rejected by the actual Order projection.
                    Assert.AreEqual(report.ClientOrderId == "TP-1", projection.TryApplyReport(report));
                    Assert.IsFalse(session.ObserveReport(generation, report, projection));
                    Assert.AreSame(before, session.Progress);
                }
                var fill = new OrderReport("TP-1", "TP-1", OrderReportKind.Fill,
                    OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m, time, 2);
                Assert.IsTrue(order.TryApplyReport(fill)); Assert.IsTrue(session.ObserveReport(generation, fill, order));
                before = session.Progress;
                Assert.IsFalse(session.ObserveReport(generation, accepted, order));
                Assert.AreSame(before, session.Progress); Assert.AreEqual(3, before.CompletedStepCount);
                Assert.AreEqual(4L, before.LastReport.CumulativeFilledQuantity);
                var result = new OrderCommandResult("TP-1", "TP-1", true, 7);
                Assert.IsTrue(session.ObserveCommandResult(generation, result));
                before = session.Progress;
                Assert.IsFalse(session.ObserveCommandResult(generation, result));
                Assert.IsFalse(session.ObserveCommandResult(generation, new OrderCommandResult("TP-1", "TP-1", true, 6)));
                Assert.AreSame(before, session.Progress);
                Assert.AreEqual(7L, before.LastCommandResult.CommandSequence);
                Assert.AreEqual(2L, before.LastReport.EventSequence);
            }
        }

        [TestMethod]
        public void RealDuplicateCommandRejectionKeepsAcceptedStepAndItsDiagnostics()
        {
            var environment = new ObservedEnvironment();
            var session = new TutorialSession(TutorialScenarioDefinition.PartialFillCancel);
            using (var vm = new MainWindowViewModel())
            {
                environment.LoadReplay(Sample);
                var order = Draft(vm); var generation = session.Generation;
                session.ObserveDraft(generation, OrderValidationError.None, order);
                var first = environment.SubmitLimitOrder(Command(order, 1));
                Assert.IsTrue(order.TryApplyReport(environment.Reports[0]));
                Assert.IsTrue(session.ObserveReport(generation, environment.Reports[0], order));
                // Real adapter reports synchronously before returning the command result.
                Assert.IsTrue(session.ObserveCommandResult(generation, first));
                var duplicate = environment.SubmitLimitOrder(Command(order, 2));
                Assert.IsFalse(duplicate.IsAccepted);
                Assert.IsTrue(session.ObserveCommandResult(generation, duplicate));
                Assert.AreEqual(1, environment.Reports.Count);
                Assert.AreEqual(TutorialStepKind.AwaitPartialFill, session.Progress.CurrentStep);
                Assert.AreEqual(2, session.Progress.CompletedStepCount);
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                Assert.AreEqual("DUPLICATE_ORDER_ID", session.Progress.LastCommandResult.ErrorCode);
                Assert.AreEqual(2L, session.Progress.LastCommandResult.CommandSequence);
                Assert.AreEqual(1L, session.Progress.LastReport.EventSequence);
            }
        }

        private static string Sample => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv");
        private static SubmitLimitOrderCommand Command(Order order, long sequence) => new SubmitLimitOrderCommand(order.ClientOrderId, order.Symbol,
            order.Side, order.Price, order.Quantity, sequence);
        private static Order Draft(MainWindowViewModel vm)
        {
            vm.Symbol = "AAPL"; vm.SelectedSide = OrderSide.Buy; vm.PriceText = "100"; vm.QuantityText = "10";
            Assert.IsTrue(vm.SubmitCommand.CanExecute(null)); vm.SubmitCommand.Execute(null); return vm.Orders.Last();
        }
        private sealed class QueueDispatcher : IUiDispatcher
        {
            private readonly Queue<Action> queue = new Queue<Action>();
            public void Post(Action action) { queue.Enqueue(action); }
            public void Drain() { int count = 0; while (queue.Count > 0) { Assert.IsTrue(count++ < 100); queue.Dequeue()(); } }
        }
        private sealed class ObservedEnvironment : IOfflineTradingEnvironment
        {
            private readonly MarketReplayLabOfflineTradingEnvironment inner = new MarketReplayLabOfflineTradingEnvironment();
            public readonly List<OrderReport> Reports = new List<OrderReport>();
            public readonly List<OrderCommandResult> Results = new List<OrderCommandResult>();
            public readonly List<ReplayAdvanceResult> Advances = new List<ReplayAdvanceResult>();
            public ObservedEnvironment() { inner.OrderReported += (s, e) => { Reports.Add(e.Report); OrderReported?.Invoke(this, e); }; }
            public event EventHandler<OrderReportEventArgs> OrderReported;
            public void LoadReplay(string path) { inner.LoadReplay(path); }
            public void StartReplay() { inner.StartReplay(); }
            public OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command) { var r = inner.SubmitLimitOrder(command); Results.Add(r); return r; }
            public OrderCommandResult CancelOrder(CancelOrderCommand command) { var r = inner.CancelOrder(command); Results.Add(r); return r; }
            public ReplayAdvanceResult Advance(TimeSpan elapsed) { var r = inner.Advance(elapsed); Advances.Add(r); return r; }
        }
    }
}
