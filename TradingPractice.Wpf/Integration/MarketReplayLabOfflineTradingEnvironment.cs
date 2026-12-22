using System;
using System.Collections.Generic;
using MarketReplayLab.Core.MarketData;
using MarketReplayLab.Core.Replay;
using MarketReplayLab.Infrastructure.MarketData;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using ReplayOrder = MarketReplayLab.Core.Orders.LimitOrder;
using ReplaySide = MarketReplayLab.Core.Orders.OrderSide;
using ReplayOrderStatus = MarketReplayLab.Core.Orders.OrderStatus;

namespace TradingPractice.Wpf.Integration
{
    /// <summary>
    /// Local synchronous adapter. Events run on the caller's thread, which need not
    /// be a UI thread. Callers must serialize calls and must not re-enter from events.
    /// </summary>
    public sealed class MarketReplayLabOfflineTradingEnvironment : IOfflineTradingEnvironment
    {
        private readonly List<ReplayOrder> _orders = new List<ReplayOrder>();
        private readonly Dictionary<string, ReplayOrder> _ordersById =
            new Dictionary<string, ReplayOrder>(StringComparer.Ordinal);
        private ReplayMatchingSessionFactory _factory;
        private ReplayMatchingSession _session;
        private DateTimeOffset? _loadedVirtualTimeUtc;
        private long _eventSequence;

        public event EventHandler<OrderReportEventArgs> OrderReported;

        public void LoadReplay(string csvPath)
        {
            // Complete I/O and validation before replacing the current session.
            IReadOnlyList<MarketTick> ticks = new CsvMarketDataSource(csvPath).Load();
            var factory = new ReplayMatchingSessionFactory(new LoadedMarketDataSource(ticks));
            _factory = factory;
            _session = null;
            _loadedVirtualTimeUtc = ticks.Count == 0 ? (DateTimeOffset?)null : ticks[0].TimestampUtc;
            _orders.Clear();
            _ordersById.Clear();
            _eventSequence = 0;
        }

        public OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            if (_ordersById.ContainsKey(command.ClientOrderId))
                return new OrderCommandResult(command.ClientOrderId, command.ClientOrderId, false, command.CommandSequence,
                    "DUPLICATE_ORDER_ID", "The client order ID is already accepted in this session.");
            if (_factory == null)
                return RejectSubmission(command, "REPLAY_NOT_LOADED", "Load replay data before submitting.");
            if (_session != null)
                return RejectSubmission(command, "REPLAY_STARTED", "Submission closes when replay starts.");
            // The replay aggregate trims IDs; reject rather than silently change identity.
            if (!StringComparer.Ordinal.Equals(command.ClientOrderId, command.ClientOrderId.Trim()))
                return RejectSubmission(command, "INVALID_ORDER_ID", "Order IDs must not have surrounding whitespace.");

            var order = new ReplayOrder(command.ClientOrderId, command.Symbol,
                ToReplaySide(command.Side), command.LimitPrice, command.OriginalQuantity);
            _orders.Add(order);
            _ordersById.Add(order.OrderId, order);
            Publish(new OrderReport(order.OrderId, order.OrderId, OrderReportKind.Accepted,
                ToOrderStatus(order.Status), order.Quantity, 0, 0, 0, null,
                VirtualTimeUtc, NextSequence()));
            return new OrderCommandResult(order.OrderId, order.OrderId, true, command.CommandSequence);
        }

        public void StartReplay()
        {
            if (_factory == null) throw new InvalidOperationException("Load replay data first.");
            if (_session != null) throw new InvalidOperationException("Replay has already started.");
            ReplayMatchingSession candidate = _factory.Create(_orders);
            candidate.Play();
            _session = candidate;
        }

        public ReplayAdvanceResult Advance(TimeSpan elapsed)
        {
            if (_session == null) throw new InvalidOperationException("Start replay first.");

            // Advance mutates aggregates to the final state of the entire batch.
            // Retain pre-batch totals to publish each execution's intermediate snapshot.
            var filled = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (ReplayOrder order in _orders)
                filled.Add(order.OrderId, order.FilledQuantity);

            ReplayMatchBatch batch = _session.Advance(elapsed);
            foreach (var execution in batch.Executions)
            {
                ReplayOrder order = _ordersById[execution.OrderId];
                long cumulative = checked(filled[order.OrderId] + execution.ExecutedQuantity);
                filled[order.OrderId] = cumulative;
                ReplayOrderStatus status = cumulative == order.Quantity
                    ? ReplayOrderStatus.Filled : ReplayOrderStatus.PartiallyFilled;
                Publish(new OrderReport(order.OrderId, order.OrderId, OrderReportKind.Fill,
                    ToOrderStatus(status), order.Quantity, execution.ExecutedQuantity,
                    cumulative, 0, execution.ExecutionPrice, execution.TimestampUtc, NextSequence()));
            }
            return new ReplayAdvanceResult(_session.VirtualTimeUtc, batch.MarketTicks.Count,
                _session.State == ReplayState.Completed, _eventSequence);
        }

        public OrderCommandResult CancelOrder(CancelOrderCommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            ReplayOrder order;
            if (!_ordersById.TryGetValue(command.ClientOrderId, out order)
                || !StringComparer.Ordinal.Equals(command.CoreOrderId, order.OrderId))
                return new OrderCommandResult(command.ClientOrderId, command.CoreOrderId, false, command.CommandSequence,
                    "ORDER_NOT_FOUND", "No order matches the client/core ID pair in this session.");
            if (order.Status == ReplayOrderStatus.Filled)
                return new OrderCommandResult(command.ClientOrderId, command.CoreOrderId, false, command.CommandSequence,
                    "ORDER_FILLED", "A fully filled order cannot be cancelled.");
            if (order.Status == ReplayOrderStatus.Cancelled)
                return new OrderCommandResult(order.OrderId, order.OrderId, true, command.CommandSequence);

            long cancelledQuantity = order.RemainingQuantity;
            // Before StartReplay, use a Ready session with the same aggregate references.
            // StartReplay will take a fresh order-list snapshot, including later submissions.
            ReplayMatchingSession cancellationSession = _session ?? _factory.Create(_orders);
            cancellationSession.CancelOrder(order.OrderId);
            Publish(new OrderReport(order.OrderId, order.OrderId, OrderReportKind.Cancelled,
                ToOrderStatus(order.Status), order.Quantity, 0, order.FilledQuantity,
                cancelledQuantity, null, VirtualTimeUtc, NextSequence()));
            return new OrderCommandResult(order.OrderId, order.OrderId, true, command.CommandSequence);
        }

        private DateTimeOffset? VirtualTimeUtc => _session == null
            ? _loadedVirtualTimeUtc : _session.VirtualTimeUtc;

        private OrderCommandResult RejectSubmission(SubmitLimitOrderCommand command,
            string errorCode, string errorMessage)
        {
            Publish(new OrderReport(command.ClientOrderId, null, OrderReportKind.Rejected,
                OrderStatus.Rejected, command.OriginalQuantity, 0, 0, 0, null,
                VirtualTimeUtc, NextSequence(), errorCode, errorMessage));
            return new OrderCommandResult(command.ClientOrderId, null, false, command.CommandSequence, errorCode, errorMessage);
        }

        private long NextSequence()
        {
            return checked(++_eventSequence);
        }

        private void Publish(OrderReport report)
        {
            OrderReported?.Invoke(this, new OrderReportEventArgs(report));
        }

        private static ReplaySide ToReplaySide(OrderSide side)
        {
            switch (side)
            {
                case OrderSide.Buy: return ReplaySide.Buy;
                case OrderSide.Sell: return ReplaySide.Sell;
                default: throw new ArgumentOutOfRangeException(nameof(side));
            }
        }

        private static OrderStatus ToOrderStatus(ReplayOrderStatus status)
        {
            switch (status)
            {
                case ReplayOrderStatus.Submitted: return OrderStatus.Submitted;
                case ReplayOrderStatus.PartiallyFilled: return OrderStatus.PartiallyFilled;
                case ReplayOrderStatus.Filled: return OrderStatus.Filled;
                case ReplayOrderStatus.Cancelled: return OrderStatus.Cancelled;
                default: throw new ArgumentOutOfRangeException(nameof(status));
            }
        }

        private sealed class LoadedMarketDataSource : IMarketDataSource
        {
            private readonly IReadOnlyList<MarketTick> _ticks;

            internal LoadedMarketDataSource(IReadOnlyList<MarketTick> ticks)
            {
                _ticks = ticks;
            }

            public IReadOnlyList<MarketTick> Load()
            {
                return _ticks;
            }
        }
    }
}
