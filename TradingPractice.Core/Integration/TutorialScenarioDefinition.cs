using System;
using System.Collections.Generic;
using TradingPractice.Core.Models;

namespace TradingPractice.Core.Integration
{
    [Flags]
    public enum TutorialDraftMismatch
    {
        None = 0,
        Symbol = 1,
        Side = 2,
        Price = 4,
        Quantity = 8
    }

    public enum TutorialStepKind
    {
        AwaitValidDraft,
        AwaitAcceptance,
        AwaitPartialFill,
        AwaitCancellation,
        AwaitPostCancellationTick,
        Completed
    }

    /// <summary>
    /// Immutable learning targets, not a second order validator or matching engine.
    /// Resource keys are presentation identifiers; Core contains no localized UI text.
    /// </summary>
    public sealed class TutorialScenarioDefinition
    {
        private TutorialScenarioDefinition(string id, string nameKey, TutorialStepKind[] steps,
            string symbol = null, OrderSide? side = null, decimal? price = null,
            long? quantity = null, long? filledQuantity = null)
        {
            Id = id;
            NameKey = nameKey;
            Steps = Array.AsReadOnly((TutorialStepKind[])steps.Clone());
            Symbol = symbol;
            Side = side;
            Price = price;
            Quantity = quantity;
            FilledQuantity = filledQuantity;
        }

        public static TutorialScenarioDefinition ValidDraft { get; } = new TutorialScenarioDefinition(
            "valid-draft", "Tutorial_ValidDraft", new[] { TutorialStepKind.AwaitValidDraft });

        public static TutorialScenarioDefinition SubmitOrder { get; } = new TutorialScenarioDefinition(
            "submit-order", "Tutorial_SubmitOrder",
            new[] { TutorialStepKind.AwaitValidDraft, TutorialStepKind.AwaitAcceptance });

        public static TutorialScenarioDefinition PartialFillCancel { get; } = new TutorialScenarioDefinition(
            "partial-fill-cancel", "Tutorial_PartialFillCancel",
            new[] { TutorialStepKind.AwaitValidDraft, TutorialStepKind.AwaitAcceptance,
                TutorialStepKind.AwaitPartialFill, TutorialStepKind.AwaitCancellation,
                TutorialStepKind.AwaitPostCancellationTick }, "AAPL", OrderSide.Buy, 100m, 10L, 4L);

        public static IReadOnlyList<TutorialScenarioDefinition> All { get; } =
            Array.AsReadOnly(new[] { ValidDraft, SubmitOrder, PartialFillCancel });

        public string Id { get; }
        public string NameKey { get; }
        public IReadOnlyList<TutorialStepKind> Steps { get; }
        public string Symbol { get; }
        public OrderSide? Side { get; }
        public decimal? Price { get; }
        public long? Quantity { get; }
        public long? FilledQuantity { get; }

        /// <summary>Task differences, not order validation or a core submission rejection.</summary>
        public TutorialDraftMismatch GetDraftMismatch(Order draft)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            var mismatch = TutorialDraftMismatch.None;
            if (Symbol != null && !string.Equals(Symbol, draft.Symbol, StringComparison.Ordinal))
                mismatch |= TutorialDraftMismatch.Symbol;
            if (Side.HasValue && Side.Value != draft.Side) mismatch |= TutorialDraftMismatch.Side;
            if (Price.HasValue && Price.Value != draft.Price) mismatch |= TutorialDraftMismatch.Price;
            if (Quantity.HasValue && Quantity.Value != draft.Quantity) mismatch |= TutorialDraftMismatch.Quantity;
            return mismatch;
        }

        internal bool MatchesDraft(Order draft) => GetDraftMismatch(draft) == TutorialDraftMismatch.None;
    }
}
