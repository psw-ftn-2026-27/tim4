namespace Payment.Domain.PriceHistory;

public enum PriceChangeReason
{
    RegularPriceChanged = 1,
    DiscountStarted = 2,
    DiscountEnded = 3
}
