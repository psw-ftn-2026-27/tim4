namespace Payment.Domain.Refunds;

public sealed record RefundPurchaseObservation(Guid ItemId, DateTime PurchasedAt);
