namespace Payment.Domain.Refunds;

public sealed record RefundObservation(Guid Id, Guid BuyerId, Guid PurchaseItemId, Guid EntityId,
    RefundReason Reason, RefundStatus Status, long PaidAmount, DateTime SubmittedAt, DateTime? DecidedAt);
