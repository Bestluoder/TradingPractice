using System;

using System.ComponentModel;
using System.Globalization;
using TradingPractice.Core.Integration;

namespace TradingPractice.Core.Models
{
    public enum OrderSide
    {
        Buy,
        Sell
    }

    public enum OrderStatus
    {
        Pending,
        Submitted,
        PartiallyFilled,
        Filled,
        Rejected,
        Cancelled
    }

    public class Order : INotifyPropertyChanged
    {
        private OrderStatus _status;
        private int _orderId;
        private long _quantity;

        public event PropertyChangedEventHandler PropertyChanged;

        public int OrderId
        {
            get { return _orderId; }
            set
            {
                if (_orderId == value) return;
                _orderId = value;
                OnPropertyChanged(nameof(OrderId));
                OnPropertyChanged(nameof(ClientOrderId));
            }
        }

        public string ClientOrderId => "TP-" + OrderId.ToString(CultureInfo.InvariantCulture);

        public string CoreOrderId { get; private set; }

        public DateTime CreatedAt { get; set; }

        public string Symbol { get; set; }

        public OrderSide Side { get; set; }

        public decimal Price { get; set; }

        public long Quantity
        {
            get { return _quantity; }
            set
            {
                if (_quantity == value) return;
                _quantity = value;
                OnPropertyChanged(nameof(Quantity));
                OnPropertyChanged(nameof(UnfilledQuantity));
            }
        }

        public long FilledQuantity { get; private set; }

        public long CancelledQuantity { get; private set; }

        // Arithmetic remainder deliberately includes quantities that were cancelled.
        public long UnfilledQuantity => Quantity - FilledQuantity;

        public long ActiveRemainingQuantity { get; private set; }

        public decimal? LastFillPrice { get; private set; }

        public DateTimeOffset? LastFillTimeUtc { get; private set; }

        public long LastAppliedEventSequence { get; private set; }

        public OrderStatus Status
        {
            get
            {
                return _status;
            }
            set
            {
                if (_status == value)
                {
                    return;
                }

                _status = value;
                OnPropertyChanged(nameof(Status));
            }
        }

        public bool TryApplyReport(OrderReport report)
        {
            if (report == null ||
                !string.Equals(ClientOrderId, report.ClientOrderId, StringComparison.Ordinal) ||
                report.OriginalQuantity != Quantity ||
                report.EventSequence <= LastAppliedEventSequence)
            {
                return false;
            }

            if (LastAppliedEventSequence == 0)
            {
                // A fill cannot establish acceptance or resurrect a locally cancelled order.
                if ((Status != OrderStatus.Pending && Status != OrderStatus.Submitted) ||
                    (report.Kind != OrderReportKind.Accepted && report.Kind != OrderReportKind.Rejected))
                {
                    return false;
                }
            }
            else if (!string.Equals(CoreOrderId, report.CoreOrderId, StringComparison.Ordinal))
            {
                return false;
            }

            string previousCoreId = CoreOrderId;
            OrderStatus previousStatus = Status;
            long previousFilled = FilledQuantity;
            long previousCancelled = CancelledQuantity;
            long previousUnfilled = UnfilledQuantity;
            long previousActive = ActiveRemainingQuantity;
            decimal? previousFillPrice = LastFillPrice;
            DateTimeOffset? previousFillTime = LastFillTimeUtc;

            // Commit the complete snapshot before notifying any binding observer.
            CoreOrderId = report.CoreOrderId;
            _status = report.Status;
            FilledQuantity = report.CumulativeFilledQuantity;
            CancelledQuantity = report.CancelledQuantity;
            ActiveRemainingQuantity = report.ActiveRemainingQuantity;
            LastAppliedEventSequence = report.EventSequence;
            if (report.Kind == OrderReportKind.Fill)
            {
                LastFillPrice = report.LastFillPrice;
                LastFillTimeUtc = report.VirtualTimeUtc;
            }

            NotifyIfChanged(previousCoreId, CoreOrderId, nameof(CoreOrderId));
            NotifyIfChanged(previousFilled, FilledQuantity, nameof(FilledQuantity));
            NotifyIfChanged(previousCancelled, CancelledQuantity, nameof(CancelledQuantity));
            NotifyIfChanged(previousUnfilled, UnfilledQuantity, nameof(UnfilledQuantity));
            NotifyIfChanged(previousActive, ActiveRemainingQuantity, nameof(ActiveRemainingQuantity));
            NotifyIfChanged(previousFillPrice, LastFillPrice, nameof(LastFillPrice));
            NotifyIfChanged(previousFillTime, LastFillTimeUtc, nameof(LastFillTimeUtc));
            OnPropertyChanged(nameof(LastAppliedEventSequence));
            NotifyIfChanged(previousStatus, Status, nameof(Status));
            return true;
        }

        public bool TryCancel()
        {
            if (Status != OrderStatus.Pending)
            {
                return false;
            }

            long previousCancelled = CancelledQuantity;
            long previousActive = ActiveRemainingQuantity;
            CancelledQuantity = Quantity;
            ActiveRemainingQuantity = 0;
            _status = OrderStatus.Cancelled;
            NotifyIfChanged(previousCancelled, CancelledQuantity, nameof(CancelledQuantity));
            NotifyIfChanged(previousActive, ActiveRemainingQuantity, nameof(ActiveRemainingQuantity));
            OnPropertyChanged(nameof(Status));
            return true;
        }

        public bool TrySubmit()
        {
            if (Status != OrderStatus.Pending)
            {
                return false;
            }

            Status = OrderStatus.Submitted;
            return true;
        }

        private void NotifyIfChanged<T>(T previous, T current, string propertyName)
        {
            if (!object.Equals(previous, current))
            {
                OnPropertyChanged(propertyName);
            }
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
