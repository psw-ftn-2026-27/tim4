namespace Payment.Domain.PriceAlertLists;

public enum PriceAlertStatus
{
    Active = 1,
    TriggeredByPriceDrop = 2,
    EndedByPurchase = 3
}
