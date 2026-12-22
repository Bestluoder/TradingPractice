using System;
using TradingPractice.Core.Models;

namespace TradingPractice.Core.Integration
{
    /// <summary>
    /// A request, not evidence that an order was accepted. IDs are session-scoped,
    /// compared with StringComparer.Ordinal, and preserved without normalization.
    /// </summary>
    public sealed class SubmitLimitOrderCommand
    {
        public SubmitLimitOrderCommand(string clientOrderId, string symbol, OrderSide side,
            decimal limitPrice, long originalQuantity, long commandSequence)
        {
            CommandSequence = ContractGuard.PositiveSequence(commandSequence);
            ClientOrderId = ContractGuard.RequiredText(clientOrderId, nameof(clientOrderId));
            Symbol = ContractGuard.RequiredText(symbol, nameof(symbol));
            if (side != OrderSide.Buy && side != OrderSide.Sell)
                throw new ArgumentOutOfRangeException(nameof(side));
            if (limitPrice <= 0m)
                throw new ArgumentOutOfRangeException(nameof(limitPrice));
            if (originalQuantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(originalQuantity));
            Side = side;
            LimitPrice = limitPrice;
            OriginalQuantity = originalQuantity;
        }

        public string ClientOrderId { get; }
        public string Symbol { get; }
        public OrderSide Side { get; }
        public decimal LimitPrice { get; }
        public long OriginalQuantity { get; }
        /// <summary>Caller-supplied command correlation, independent of report EventSequence.</summary>
        public long CommandSequence { get; }
    }

    /// <summary>Requests cancellation of the exact client/core ID pair in the current session.</summary>
    public sealed class CancelOrderCommand
    {
        public CancelOrderCommand(string clientOrderId, string coreOrderId, long commandSequence)
        {
            CommandSequence = ContractGuard.PositiveSequence(commandSequence);
            ClientOrderId = ContractGuard.RequiredText(clientOrderId, nameof(clientOrderId));
            CoreOrderId = ContractGuard.RequiredText(coreOrderId, nameof(coreOrderId));
        }

        public string ClientOrderId { get; }
        public string CoreOrderId { get; }
        /// <summary>Caller-supplied command correlation; only positivity is validated.</summary>
        public long CommandSequence { get; }
    }

    /// <summary>
    /// Synchronous command outcome. IsAccepted is not an order status or a fill;
    /// use OrderReport for the resulting order state. Rejection carries diagnostics
    /// and does not mutate an existing order. CoreOrderId may be null on rejection.
    /// </summary>
    public sealed class OrderCommandResult
    {
        public OrderCommandResult(string clientOrderId, string coreOrderId, bool isAccepted, long commandSequence,
            string errorCode = null, string errorMessage = null)
        {
            CommandSequence = ContractGuard.PositiveSequence(commandSequence);
            ClientOrderId = ContractGuard.RequiredText(clientOrderId, nameof(clientOrderId));
            CoreOrderId = ContractGuard.CoreId(coreOrderId, isAccepted);
            ContractGuard.Diagnostics(!isAccepted, errorCode, errorMessage);
            IsAccepted = isAccepted;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }

        public string ClientOrderId { get; }
        public string CoreOrderId { get; }
        public bool IsAccepted { get; }
        /// <summary>The input command's unchanged sequence, on both acceptance and rejection.</summary>
        public long CommandSequence { get; }
        public string ErrorCode { get; }
        public string ErrorMessage { get; }
    }

    internal static class ContractGuard
    {
        internal static long PositiveSequence(long commandSequence)
        {
            if (commandSequence <= 0)
                throw new ArgumentOutOfRangeException(nameof(commandSequence));
            return commandSequence;
        }

        internal static string RequiredText(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A non-blank value is required.", name);
            return value;
        }

        internal static string CoreId(string value, bool required)
        {
            return required || value != null ? RequiredText(value, "coreOrderId") : null;
        }

        internal static void Diagnostics(bool rejected, string errorCode, string errorMessage)
        {
            if (rejected)
            {
                RequiredText(errorCode, nameof(errorCode));
                RequiredText(errorMessage, nameof(errorMessage));
            }
            else if (errorCode != null || errorMessage != null)
            {
                throw new ArgumentException("Successful outcomes must not contain error diagnostics.");
            }
        }
    }
}
