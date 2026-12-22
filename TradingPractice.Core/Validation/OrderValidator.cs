using System;
using TradingPractice.Core.Models;

namespace TradingPractice.Core.Validation
{
    public sealed class OrderValidator
    {
        public OrderValidationError Validate(
            SubmitOrderRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.Symbol))
            {
                return OrderValidationError.SymbolRequired;
            }

            if (request.Price <= 0) return OrderValidationError.PriceMustBePositive;

            if (request.Quantity <= 0) return OrderValidationError.QuantityMustBePositive;

            if (request.Side != OrderSide.Buy && request.Side != OrderSide.Sell)
            {
                return OrderValidationError.SideInvalid;
            }

            return OrderValidationError.None;
        }
    }
}
