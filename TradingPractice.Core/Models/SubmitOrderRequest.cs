namespace TradingPractice.Core.Models
{
    public sealed class SubmitOrderRequest
    {
        public string Symbol { get; set; }

        public OrderSide Side { get; set; }

        public decimal Price { get; set; }

        public int Quantity { get; set; }
    }
}