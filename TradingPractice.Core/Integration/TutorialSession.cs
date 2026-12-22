using System;
using TradingPractice.Core.Models;
using TradingPractice.Core.Validation;

namespace TradingPractice.Core.Integration
{
    /// <summary>Immutable evidence for presentation. No mutable Order is retained.</summary>
    public sealed class TutorialProgress
    {
        internal TutorialProgress(TutorialScenarioDefinition definition, Guid generation, int completed,
            OrderValidationError validationError, OrderCommandResult commandResult,
            OrderReport report, ReplayAdvanceResult advance)
        {
            Generation = generation;
            CompletedStepCount = completed;
            CurrentStep = completed == definition.Steps.Count
                ? TutorialStepKind.Completed : definition.Steps[completed];
            ValidationError = validationError;
            LastCommandResult = commandResult;
            LastReport = report;
            LastAdvance = advance;
        }

        public Guid Generation { get; }
        public int CompletedStepCount { get; }
        public TutorialStepKind CurrentStep { get; }
        public bool IsCompleted => CurrentStep == TutorialStepKind.Completed;
        public OrderValidationError ValidationError { get; }
        public OrderCommandResult LastCommandResult { get; }
        public OrderReport LastReport { get; }
        public ReplayAdvanceResult LastAdvance { get; }
    }

    /// <summary>
    /// Single-caller observer of real outcomes. Call ObserveReport immediately AFTER a successful
    /// Order.TryApplyReport, before applying the next report. Capture Generation when subscribing
    /// or queuing a callback, never when delivering it. Restart must accompany a new replay session;
    /// it only resets teaching evidence, not the environment or its subscriptions.
    /// No mode/language toggle is needed here: observation continues even when teaching is hidden.
    /// </summary>
    public sealed class TutorialSession
    {
        private string clientOrderId;
        private string symbol;
        private OrderSide side;
        private decimal price;
        private long quantity;

        public TutorialSession(TutorialScenarioDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Restart();
        }

        public TutorialScenarioDefinition Definition { get; }
        public Guid Generation { get; private set; }
        public TutorialProgress Progress { get; private set; }

        public Guid Restart()
        {
            Generation = Guid.NewGuid();
            clientOrderId = null;
            symbol = null;
            side = default(OrderSide);
            price = 0m;
            quantity = 0;
            Progress = new TutorialProgress(Definition, Generation, 0, OrderValidationError.None, null, null, null);
            return Generation;
        }

        /// <summary>
        /// Supply the formal validator result and the draft actually created by the command.
        /// Text parsing errors are not OrderValidationError and need a future UI-boundary observation.
        /// This method does not validate requests again or create orders.
        /// </summary>
        public bool ObserveDraft(Guid generation, OrderValidationError error, Order draft)
        {
            if (generation != Generation || Progress.CurrentStep != TutorialStepKind.AwaitValidDraft
                || !Enum.IsDefined(typeof(OrderValidationError), error)) return false;
            if (error != OrderValidationError.None)
            {
                if (draft != null || error == Progress.ValidationError) return false;
                Publish(0, error, null, null, null);
                return true;
            }
            if (draft == null || draft.Status != OrderStatus.Pending || draft.LastAppliedEventSequence != 0
                || !Definition.MatchesDraft(draft)) return false;

            clientOrderId = draft.ClientOrderId;
            symbol = draft.Symbol;
            side = draft.Side;
            price = draft.Price;
            quantity = draft.Quantity;
            Publish(1, OrderValidationError.None, null, null, null);
            return true;
        }

        /// <summary>Command success is feedback only, never evidence of order acceptance.</summary>
        public bool ObserveCommandResult(Guid generation, OrderCommandResult result)
        {
            if (generation != Generation || result == null || clientOrderId == null
                || !Same(clientOrderId, result.ClientOrderId)
                || (Progress.LastCommandResult != null
                    && result.CommandSequence <= Progress.LastCommandResult.CommandSequence)
                || (Progress.LastReport?.CoreOrderId != null && result.CoreOrderId != null
                    && !Same(Progress.LastReport.CoreOrderId, result.CoreOrderId))) return false;
            // Reports may arrive synchronously before the command returns. The two sequences
            // are deliberately not compared, and completion does not discard command feedback.
            Publish(Progress.CompletedStepCount, Progress.ValidationError, result, Progress.LastReport, Progress.LastAdvance);
            return true;
        }

        public bool ObserveReport(Guid generation, OrderReport report, Order projectedOrder)
        {
            if (generation != Generation || report == null || Progress.IsCompleted
                || !MatchesProjection(report, projectedOrder)
                || (Progress.LastReport != null && (report.EventSequence <= Progress.LastReport.EventSequence
                    || !Same(Progress.LastReport.CoreOrderId, report.CoreOrderId)
                    || (Progress.LastReport.VirtualTimeUtc.HasValue && report.VirtualTimeUtc.HasValue
                        && report.VirtualTimeUtc.Value < Progress.LastReport.VirtualTimeUtc.Value)))) return false;

            int completed = Progress.CompletedStepCount;
            switch (Progress.CurrentStep)
            {
                case TutorialStepKind.AwaitAcceptance:
                    if (report.Kind != OrderReportKind.Accepted && report.Kind != OrderReportKind.Rejected) return false;
                    if (report.Kind == OrderReportKind.Accepted) completed++;
                    break;
                case TutorialStepKind.AwaitPartialFill:
                    if (report.Kind != OrderReportKind.Fill) return false;
                    if (IsTargetFill(report)) completed++;
                    break;
                case TutorialStepKind.AwaitCancellation:
                    // Further fills are retained but cannot satisfy the fixed cancellation goal.
                    if (report.Kind == OrderReportKind.Fill) break;
                    if (report.Kind != OrderReportKind.Cancelled || !IsTargetCancellation(report)) return false;
                    completed++;
                    break;
                default:
                    return false;
            }
            Publish(completed, Progress.ValidationError, Progress.LastCommandResult, report, Progress.LastAdvance);
            return true;
        }

        /// <summary>
        /// The fixed single-order fixture must actually process later data after cancellation,
        /// finish replay, and publish no new reports. This is evidence for that fixture only,
        /// not a claim about arbitrary future data or sessions with unrelated orders.
        /// </summary>
        public bool ObserveAdvance(Guid generation, ReplayAdvanceResult result, Order projectedOrder)
        {
            var cancelled = Progress.LastReport;
            if (generation != Generation || result == null
                || Progress.CurrentStep != TutorialStepKind.AwaitPostCancellationTick
                || cancelled == null || !MatchesProjection(cancelled, projectedOrder)
                || !result.IsCompleted || result.ProcessedTickCount <= 0
                || result.LastEventSequence != cancelled.EventSequence
                || !result.VirtualTimeUtc.HasValue || !cancelled.VirtualTimeUtc.HasValue
                || result.VirtualTimeUtc.Value <= cancelled.VirtualTimeUtc.Value) return false;
            Publish(Progress.CompletedStepCount + 1, Progress.ValidationError,
                Progress.LastCommandResult, cancelled, result);
            return true;
        }

        private bool IsTargetFill(OrderReport report)
        {
            return report.Status == OrderStatus.PartiallyFilled
                && report.CumulativeFilledQuantity == Definition.FilledQuantity
                && report.LastFillPrice == Definition.Price && report.VirtualTimeUtc.HasValue;
        }

        private bool IsTargetCancellation(OrderReport report)
        {
            return Progress.LastReport != null && IsTargetFill(Progress.LastReport)
                && report.CumulativeFilledQuantity == Definition.FilledQuantity
                && report.CancelledQuantity == quantity - Definition.FilledQuantity
                && report.UnfilledQuantity == quantity - Definition.FilledQuantity
                && report.ActiveRemainingQuantity == 0 && report.VirtualTimeUtc.HasValue;
        }

        private bool MatchesProjection(OrderReport report, Order order)
        {
            return clientOrderId != null && order != null && Same(clientOrderId, report.ClientOrderId)
                && Same(clientOrderId, order.ClientOrderId) && Same(symbol, order.Symbol)
                && side == order.Side && price == order.Price && quantity == order.Quantity
                && quantity == report.OriginalQuantity && Same(order.CoreOrderId, report.CoreOrderId)
                && order.LastAppliedEventSequence == report.EventSequence && order.Status == report.Status
                && order.FilledQuantity == report.CumulativeFilledQuantity
                && order.CancelledQuantity == report.CancelledQuantity
                && order.UnfilledQuantity == report.UnfilledQuantity
                && order.ActiveRemainingQuantity == report.ActiveRemainingQuantity
                && (report.Kind != OrderReportKind.Fill
                    || (order.LastFillPrice == report.LastFillPrice && order.LastFillTimeUtc == report.VirtualTimeUtc));
        }

        private void Publish(int completed, OrderValidationError error, OrderCommandResult result,
            OrderReport report, ReplayAdvanceResult advance)
        {
            Progress = new TutorialProgress(Definition, Generation, completed, error, result, report, advance);
        }

        private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.Ordinal);
    }
}
