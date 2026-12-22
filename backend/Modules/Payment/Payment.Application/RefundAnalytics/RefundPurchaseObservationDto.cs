using Payment.Domain.Refunds;

namespace Payment.Application.RefundAnalytics;

public sealed record RefundPurchaseObservationDto(Guid ItemId, DateTime PurchasedAt)
{
    public RefundPurchaseObservation ToDomain() => new(ItemId, PurchasedAt);
}
