using Payment.Domain.Refunds;

namespace Payment.Application.RefundAnalytics;

public sealed record RefundObservationDto(Guid Id, Guid BuyerId, Guid PurchaseItemId, Guid EntityId,
    RefundReason Reason, RefundStatus Status, long PaidAmount, DateTime SubmittedAt, DateTime? DecidedAt)
{
    public RefundObservation ToDomain() => new(Id, BuyerId, PurchaseItemId, EntityId, Reason, Status, PaidAmount, SubmittedAt, DecidedAt);
}
