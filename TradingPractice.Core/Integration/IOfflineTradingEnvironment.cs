using System;

namespace TradingPractice.Core.Integration
{
    /// <summary>
    /// Synchronous, single-caller contract. Commands, replay and events share the calling
    /// thread; subscribers must not re-enter the environment or throw. No Dispatcher,
    /// background delivery, retries or persistence are implied. Implementations own
    /// session state and must enforce these rules; these declarations do not implement it.
    /// </summary>
    public interface IOfflineTradingEnvironment
    {
        /// <summary>
        /// The sole stream of immutable order snapshots, emitted before the producing
        /// method returns. EventSequence increases once per report across all orders;
        /// equal virtual times are ordered by this sequence. Consumers subscribe first.
        /// </summary>
        event EventHandler<OrderReportEventArgs> OrderReported;

        /// <summary>
        /// Load local CSV into a fresh session, clear orders and reset event sequence to 0.
        /// Failure throws without replacing the previous session. Virtual time starts at
        /// the first tick (null for empty data); no playback or report occurs here.
        /// </summary>
        void LoadReplay(string csvPath);

        /// <summary>
        /// Allowed only after LoadReplay and before the first StartReplay. Client IDs
        /// must be unique within this session using ordinal, case-sensitive comparison.
        /// Success assigns a core ID and emits Accepted/Submitted (no fill). Business
        /// rejection returns IsAccepted=false with diagnostics; a new rejected request
        /// emits Rejected/Rejected. Duplicate-ID rejection emits no order report so it
        /// cannot overwrite the existing order. Malformed/null arguments throw.
        /// </summary>
        OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command);

        /// <summary>
        /// Start the loaded replay without consuming ticks. Closes submission for this
        /// session, including after completion; load a new session to submit again.
        /// Requires a loaded, not previously started session, otherwise throws.
        /// </summary>
        void StartReplay();

        /// <summary>
        /// Advance by nonnegative virtual elapsed time, with no wall clock or speed factor.
        /// Requires StartReplay. Process due ticks in source order, publishing each fill
        /// in matching order before return. Advance(Zero) includes the initial timestamp.
        /// Completed replay is a no-op. Negative elapsed or invalid lifecycle throws.
        /// </summary>
        ReplayAdvanceResult Advance(TimeSpan elapsed);

        /// <summary>
        /// Cancel the exact client/core ID pair before or during replay, or after completion.
        /// Success on an active order emits Cancelled with effective remainder 0 before
        /// return. Unknown/mismatched IDs or Filled orders return a rejected command result
        /// without an order report or mutation. Repeated cancellation is an accepted no-op
        /// with no duplicate report. Cancelling does not advance replay time.
        /// </summary>
        OrderCommandResult CancelOrder(CancelOrderCommand command);
    }
}
