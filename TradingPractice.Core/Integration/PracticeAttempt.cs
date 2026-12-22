using System;
using TradingPractice.Core.Models;
using TradingPractice.Core.Validation;

namespace TradingPractice.Core.Integration
{
    public enum PracticeCompletionKind
    {
        NotCompleted,
        Guided,
        Independent
    }

    /// <summary>
    /// One single-caller practice attempt, separate from trading and hint presentation.
    /// Owns fresh tutorial evidence; never accepts an old session/progress as completion.
    /// A new instance must accompany a new practice round; this does not load/reset replay.
    /// Future UI integration must capture Generation when queuing observations or hint changes.
    /// </summary>
    public sealed class PracticeAttempt
    {
        private readonly TutorialSession session;
        private bool hintsEnabled;
        private bool hasUsedHints;

        public PracticeAttempt(TutorialScenarioDefinition definition, bool hintsEnabled)
        {
            session = new TutorialSession(definition);
            this.hintsEnabled = hintsEnabled;
            hasUsedHints = hintsEnabled;
        }

        public TutorialScenarioDefinition Definition => session.Definition;
        public Guid Generation => session.Generation;
        public TutorialProgress Progress => session.Progress;
        public bool HintsEnabled => hintsEnabled;
        /// <summary>Sticky history within this attempt, not the current visibility setting.</summary>
        public bool HasUsedHints => hasUsedHints;
        public bool IsIndependentEligible => !hasUsedHints;
        public PracticeCompletionKind CompletionKind => !Progress.IsCompleted
            ? PracticeCompletionKind.NotCompleted
            : hasUsedHints ? PracticeCompletionKind.Guided : PracticeCompletionKind.Independent;

        /// <summary>
        /// True means the current attempt changed. Hiding hints never restores eligibility.
        /// Completed attempts are closed: later help viewing cannot rewrite their result/history.
        /// Such post-completion presentation belongs to the UI, not this attempt.
        /// </summary>
        public bool SetHintsEnabled(Guid generation, bool enabled)
        {
            if (!CanObserve(generation) || hintsEnabled == enabled) return false;
            hintsEnabled = enabled;
            hasUsedHints |= enabled;
            return true;
        }

        // Forward evidence to the existing rules rather than duplicate their state machine.
        // Call ObserveReport only after Order.TryApplyReport succeeds, as in TutorialSession.
        public bool ObserveDraft(Guid generation, OrderValidationError error, Order draft) =>
            CanObserve(generation) && session.ObserveDraft(generation, error, draft);

        public bool ObserveCommandResult(Guid generation, OrderCommandResult result) =>
            CanObserve(generation) && session.ObserveCommandResult(generation, result);

        public bool ObserveReport(Guid generation, OrderReport report, Order projectedOrder) =>
            CanObserve(generation) && session.ObserveReport(generation, report, projectedOrder);

        public bool ObserveAdvance(Guid generation, ReplayAdvanceResult result, Order projectedOrder) =>
            CanObserve(generation) && session.ObserveAdvance(generation, result, projectedOrder);

        private bool CanObserve(Guid generation) =>
            generation == Generation && !Progress.IsCompleted;
    }
}
