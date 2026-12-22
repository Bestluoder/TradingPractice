using System;
using TradingPractice.Core.Models;

namespace TradingPractice.Core.Integration
{
    public enum OrderReportKind
    {
        Accepted,
        Rejected,
        Fill,
        Cancelled
    }

    /// <summary>
    /// Immutable post-event snapshot. Submitted here means accepted by the offline
    /// core; it does not change the legacy Order.TrySubmit behavior. Pending is not
    /// a core report state. CancelledQuantity is cumulative, not a new fill.
    /// </summary>
    public sealed class OrderReport
    {
        public OrderReport(string clientOrderId, string coreOrderId, OrderReportKind kind,
            OrderStatus status, long originalQuantity, long lastFillQuantity,
            long cumulativeFilledQuantity, long cancelledQuantity, decimal? lastFillPrice,
            DateTimeOffset? virtualTimeUtc, long eventSequence,
            string errorCode = null, string errorMessage = null)
        {
            ClientOrderId = ContractGuard.RequiredText(clientOrderId, nameof(clientOrderId));
            CoreOrderId = ContractGuard.CoreId(coreOrderId, kind != OrderReportKind.Rejected);
            if (originalQuantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(originalQuantity));
            if (cumulativeFilledQuantity < 0 || cumulativeFilledQuantity > originalQuantity)
                throw new ArgumentOutOfRangeException(nameof(cumulativeFilledQuantity));
            if (lastFillQuantity < 0 || lastFillQuantity > cumulativeFilledQuantity)
                throw new ArgumentOutOfRangeException(nameof(lastFillQuantity));
            // Subtraction avoids overflow even when originalQuantity is long.MaxValue.
            long unfilled = originalQuantity - cumulativeFilledQuantity;
            if (cancelledQuantity < 0 || cancelledQuantity > unfilled)
                throw new ArgumentOutOfRangeException(nameof(cancelledQuantity));
            if (eventSequence <= 0)
                throw new ArgumentOutOfRangeException(nameof(eventSequence));

            bool validState;
            switch (kind)
            {
                case OrderReportKind.Accepted:
                    validState = status == OrderStatus.Submitted
                        && cumulativeFilledQuantity == 0 && cancelledQuantity == 0;
                    break;
                case OrderReportKind.Rejected:
                    validState = status == OrderStatus.Rejected
                        && cumulativeFilledQuantity == 0 && cancelledQuantity == 0;
                    break;
                case OrderReportKind.Fill:
                    validState = cumulativeFilledQuantity > 0 && cancelledQuantity == 0
                        && (unfilled == 0 ? status == OrderStatus.Filled
                            : status == OrderStatus.PartiallyFilled);
                    break;
                case OrderReportKind.Cancelled:
                    validState = status == OrderStatus.Cancelled
                        && unfilled > 0 && cancelledQuantity == unfilled;
                    break;
                default:
                    validState = false;
                    break;
            }
            if (!validState)
                throw new ArgumentException("Report kind, status and quantities are inconsistent.");
            if (kind == OrderReportKind.Fill)
            {
                if (lastFillQuantity == 0 || !lastFillPrice.HasValue || lastFillPrice.Value <= 0m)
                    throw new ArgumentException("A fill requires a positive last quantity and price.");
            }
            else if (lastFillQuantity != 0 || lastFillPrice.HasValue)
            {
                throw new ArgumentException("Only a fill report may carry last-fill data.");
            }
            ContractGuard.Diagnostics(kind == OrderReportKind.Rejected, errorCode, errorMessage);

            Kind = kind;
            Status = status;
            OriginalQuantity = originalQuantity;
            LastFillQuantity = lastFillQuantity;
            CumulativeFilledQuantity = cumulativeFilledQuantity;
            CancelledQuantity = cancelledQuantity;
            LastFillPrice = lastFillPrice;
            VirtualTimeUtc = virtualTimeUtc?.ToUniversalTime();
            EventSequence = eventSequence;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }

        public string ClientOrderId { get; }
        public string CoreOrderId { get; }
        public OrderReportKind Kind { get; }
        public OrderStatus Status { get; }
        public long OriginalQuantity { get; }
        public long LastFillQuantity { get; }
        public long CumulativeFilledQuantity { get; }
        public long CancelledQuantity { get; }

        /// <summary>Arithmetic unfilled quantity, including any cancelled quantity.</summary>
        public long UnfilledQuantity => OriginalQuantity - CumulativeFilledQuantity;

        /// <summary>Only Submitted or PartiallyFilled orders remain eligible to match.</summary>
        public long ActiveRemainingQuantity =>
            Status == OrderStatus.Submitted || Status == OrderStatus.PartiallyFilled
                ? UnfilledQuantity : 0L;

        /// <summary>Price of this report's fill only; null for all non-fill reports.</summary>
        public decimal? LastFillPrice { get; }

        /// <summary>UTC replay time; null when no market-data time is available.</summary>
        public DateTimeOffset? VirtualTimeUtc { get; }

        /// <summary>Strictly increasing across all reports in one session, starting at 1.</summary>
        public long EventSequence { get; }
        public string ErrorCode { get; }
        public string ErrorMessage { get; }
    }

    public sealed class OrderReportEventArgs : EventArgs
    {
        public OrderReportEventArgs(OrderReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            Report = report;
        }

        public OrderReport Report { get; }
    }
}
