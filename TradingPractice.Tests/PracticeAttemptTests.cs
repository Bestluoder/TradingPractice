using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using TradingPractice.Core.Validation;
using TradingPractice.Wpf.Integration;

namespace TradingPractice.Tests
{
    [TestClass]
    public class PracticeAttemptTests
    {
        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void NewAttempt_HasFreshProgressAndExplicitHintEligibility(bool hints)
        {
            var attempt = new PracticeAttempt(TutorialScenarioDefinition.PartialFillCancel, hints);
            Assert.AreSame(TutorialScenarioDefinition.PartialFillCancel, attempt.Definition);
            Assert.AreNotEqual(Guid.Empty, attempt.Generation);
            Assert.AreEqual(attempt.Generation, attempt.Progress.Generation);
            Assert.AreEqual(0, attempt.Progress.CompletedStepCount);
            Assert.AreEqual(PracticeCompletionKind.NotCompleted, attempt.CompletionKind);
            Assert.AreEqual(hints, attempt.HintsEnabled);
            Assert.AreEqual(hints, attempt.HasUsedHints);
            Assert.AreEqual(!hints, attempt.IsIndependentEligible);
        }

        [TestMethod]
        public void HintUseIsSticky_AndTogglingNeverAdvancesProgress()
        {
            var attempt = new PracticeAttempt(TutorialScenarioDefinition.PartialFillCancel, false);
            var initial = attempt.Progress;
            Assert.IsFalse(attempt.SetHintsEnabled(attempt.Generation, false));
            Assert.IsTrue(attempt.SetHintsEnabled(attempt.Generation, true));
            Assert.IsFalse(attempt.SetHintsEnabled(attempt.Generation, true));
            Assert.IsTrue(attempt.SetHintsEnabled(attempt.Generation, false));
            Assert.IsFalse(attempt.HintsEnabled);
            Assert.IsTrue(attempt.HasUsedHints);
            Assert.IsFalse(attempt.IsIndependentEligible);
            Assert.AreSame(initial, attempt.Progress);
            Assert.AreEqual(PracticeCompletionKind.NotCompleted, attempt.CompletionKind);
        }

        [DataTestMethod]
        [DataRow(false, false, PracticeCompletionKind.Independent)]
        [DataRow(true, false, PracticeCompletionKind.Guided)]
        [DataRow(false, true, PracticeCompletionKind.Guided)]
        public void RealCsvReports_CompleteOnlyAfterLaterTick_AndClassifyHintUse(
            bool initialHints, bool openHintsMidway, PracticeCompletionKind expected)
        {
            var attempt = new PracticeAttempt(TutorialScenarioDefinition.PartialFillCancel, initialHints);
            var generation = attempt.Generation;
            var order = Draft();
            Assert.IsTrue(attempt.ObserveDraft(generation, Validate(order), order));
            var environment = new MarketReplayLabOfflineTradingEnvironment();
            var reports = new List<OrderReport>();
            environment.OrderReported += (s, e) =>
            {
                reports.Add(e.Report);
                Assert.IsTrue(order.TryApplyReport(e.Report));
                Assert.IsTrue(attempt.ObserveReport(generation, e.Report, order));
            };
            environment.LoadReplay(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "Samples", "partial-fill-cancel.csv"));
            var submitted = environment.SubmitLimitOrder(
                new SubmitLimitOrderCommand("TP-1", "AAPL", OrderSide.Buy, 100m, 10L, 1L));
            Assert.IsTrue(attempt.ObserveCommandResult(generation, submitted));
            Assert.AreEqual(2, attempt.Progress.CompletedStepCount);
            Assert.AreEqual(PracticeCompletionKind.NotCompleted, attempt.CompletionKind);
            environment.StartReplay();
            environment.Advance(TimeSpan.Zero);
            Assert.AreEqual(3, attempt.Progress.CompletedStepCount);
            Assert.AreEqual(4L, order.FilledQuantity);
            if (openHintsMidway) Assert.IsTrue(attempt.SetHintsEnabled(generation, true));
            if (attempt.HintsEnabled) Assert.IsTrue(attempt.SetHintsEnabled(generation, false));
            var cancelled = environment.CancelOrder(new CancelOrderCommand("TP-1", "TP-1", 2L));
            Assert.IsTrue(attempt.ObserveCommandResult(generation, cancelled));
            Assert.AreEqual(4, attempt.Progress.CompletedStepCount);
            Assert.AreEqual(PracticeCompletionKind.NotCompleted, attempt.CompletionKind);
            Assert.IsFalse(attempt.ObserveAdvance(generation,
                new ReplayAdvanceResult(new DateTimeOffset(2026, 9, 14, 1, 30, 1, TimeSpan.Zero),
                    0, true, 3), order));
            var later = environment.Advance(TimeSpan.FromMilliseconds(1000));
            Assert.IsTrue(attempt.ObserveAdvance(generation, later, order));
            Assert.AreEqual(5, attempt.Progress.CompletedStepCount);
            Assert.AreEqual(expected, attempt.CompletionKind);
            Assert.AreEqual(3, reports.Count);
            Assert.AreEqual(1L, reports[0].EventSequence);
            Assert.AreEqual(2L, reports[1].EventSequence);
            Assert.AreEqual(3L, reports[2].EventSequence);
            Assert.AreEqual(10L, order.Quantity);
            Assert.AreEqual(4L, order.FilledQuantity);
            Assert.AreEqual(6L, order.CancelledQuantity);
            Assert.AreEqual(6L, order.UnfilledQuantity);
            Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            var completed = attempt.Progress;
            Assert.IsFalse(attempt.ObserveAdvance(generation, later, order));
            Assert.IsFalse(attempt.ObserveReport(generation, reports[2], order));
            Assert.IsFalse(attempt.ObserveCommandResult(generation, cancelled));
            Assert.IsFalse(attempt.SetHintsEnabled(generation, true));
            Assert.AreSame(completed, attempt.Progress);
            Assert.AreEqual(expected, attempt.CompletionKind);
        }

        [TestMethod]
        public void CommandSuccessAndRejectedOrUnappliedReports_AreNotCompletion()
        {
            var attempt = new PracticeAttempt(TutorialScenarioDefinition.SubmitOrder, false);
            var order = Draft(); var generation = attempt.Generation;
            attempt.ObserveDraft(generation, Validate(order), order);
            Assert.IsTrue(attempt.ObserveCommandResult(generation,
                new OrderCommandResult("TP-1", "TP-1", true, 1)));
            Assert.AreEqual(1, attempt.Progress.CompletedStepCount);
            Assert.AreEqual(PracticeCompletionKind.NotCompleted, attempt.CompletionKind);
            var accepted = new OrderReport("TP-1", "TP-1", OrderReportKind.Accepted,
                OrderStatus.Submitted, 10, 0, 0, 0, null, null, 1);
            Assert.IsFalse(attempt.ObserveReport(generation, accepted, order));
            var rejected = new OrderReport("TP-1", null, OrderReportKind.Rejected,
                OrderStatus.Rejected, 10, 0, 0, 0, null, null, 1, "rejected", "Test rejection");
            Assert.IsTrue(order.TryApplyReport(rejected));
            Assert.IsTrue(attempt.ObserveReport(generation, rejected, order));
            Assert.AreEqual(PracticeCompletionKind.NotCompleted, attempt.CompletionKind);
            Assert.AreEqual(1, attempt.Progress.CompletedStepCount);
        }

        [TestMethod]
        public void NewAttemptResetsEligibility_AndIgnoresEveryOldGenerationInput()
        {
            var old = new PracticeAttempt(TutorialScenarioDefinition.ValidDraft, true);
            var order = Draft();
            Assert.IsTrue(old.ObserveDraft(old.Generation, Validate(order), order));
            Assert.AreEqual(PracticeCompletionKind.Guided, old.CompletionKind);
            var fresh = new PracticeAttempt(TutorialScenarioDefinition.ValidDraft, false);
            var before = fresh.Progress;
            Assert.AreNotEqual(old.Generation, fresh.Generation);
            Assert.IsFalse(fresh.SetHintsEnabled(old.Generation, true));
            Assert.IsFalse(fresh.ObserveDraft(old.Generation, Validate(order), order));
            Assert.IsFalse(fresh.ObserveCommandResult(old.Generation,
                new OrderCommandResult("TP-1", "TP-1", true, 1)));
            var report = new OrderReport("TP-1", "TP-1", OrderReportKind.Accepted,
                OrderStatus.Submitted, 10, 0, 0, 0, null, null, 1);
            Assert.IsTrue(order.TryApplyReport(report));
            Assert.IsFalse(fresh.ObserveReport(old.Generation, report, order));
            Assert.IsFalse(fresh.ObserveAdvance(old.Generation,
                new ReplayAdvanceResult(null, 1, true, 1), order));
            Assert.AreSame(before, fresh.Progress);
            Assert.IsFalse(fresh.HasUsedHints);
            Assert.IsTrue(fresh.IsIndependentEligible);
            Assert.AreEqual(PracticeCompletionKind.NotCompleted, fresh.CompletionKind);
            var newDraft = Draft();
            Assert.IsTrue(fresh.ObserveDraft(fresh.Generation, Validate(newDraft), newDraft));
            Assert.AreEqual(PracticeCompletionKind.Independent, fresh.CompletionKind);
            Assert.AreEqual(PracticeCompletionKind.Guided, old.CompletionKind);
        }

        [TestMethod]
        public void InvalidEvidenceCannotChangeEligibilityOrProgress_AndNoMutableSessionEscapes()
        {
            Assert.ThrowsException<ArgumentNullException>(() => new PracticeAttempt(null, false));
            var attempt = new PracticeAttempt(TutorialScenarioDefinition.PartialFillCancel, false);
            var before = attempt.Progress;
            Assert.IsFalse(attempt.ObserveDraft(attempt.Generation, OrderValidationError.None, null));
            Assert.IsFalse(attempt.ObserveCommandResult(attempt.Generation, null));
            Assert.IsFalse(attempt.ObserveReport(attempt.Generation, null, null));
            Assert.IsFalse(attempt.ObserveAdvance(attempt.Generation, null, null));
            var wrong = Draft(); wrong.Quantity = 5;
            Assert.IsFalse(attempt.ObserveDraft(attempt.Generation, Validate(wrong), wrong));
            Assert.AreSame(before, attempt.Progress);
            Assert.IsTrue(attempt.IsIndependentEligible);
            Assert.IsFalse(attempt.HasUsedHints);
            foreach (var property in typeof(PracticeAttempt).GetProperties())
            {
                Assert.IsNull(property.GetSetMethod());
                Assert.AreNotEqual(typeof(TutorialSession), property.PropertyType);
            }
            Assert.IsNull(typeof(PracticeAttempt).GetMethod("Restart"));
            Assert.IsNull(typeof(PracticeAttempt).GetMethod("Reset"));
            var constructors = typeof(PracticeAttempt).GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            Assert.AreEqual(1, constructors.Length);
            Assert.AreEqual(typeof(TutorialScenarioDefinition), constructors[0].GetParameters()[0].ParameterType);
            Assert.AreEqual(typeof(bool), constructors[0].GetParameters()[1].ParameterType);
        }

        private static Order Draft() => new Order
        {
            OrderId = 1, Symbol = "AAPL", Side = OrderSide.Buy, Price = 100m, Quantity = 10,
            Status = OrderStatus.Pending
        };

        private static OrderValidationError Validate(Order order) => new OrderValidator().Validate(
            new SubmitOrderRequest { Symbol = order.Symbol, Side = order.Side,
                Price = order.Price, Quantity = checked((int)order.Quantity) });
    }
}
