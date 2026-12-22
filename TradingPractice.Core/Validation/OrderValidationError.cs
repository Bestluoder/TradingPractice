namespace TradingPractice.Core.Validation
{
    public enum OrderValidationError
    {
        None,
        SymbolRequired,
        PriceMustBePositive,
        QuantityMustBePositive,
        SideInvalid
    }
}
