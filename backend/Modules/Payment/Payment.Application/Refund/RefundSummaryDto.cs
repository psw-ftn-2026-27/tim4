using Payment.Domain.Refunds;

namespace Payment.Application.Refund;

public sealed record RefundSummaryDto(Guid Id, Guid PurchaseId, Guid PurchaseItemId, string Name, long PaidAmount,
    DateTime SubmittedAt, RefundReason Reason, RefundStatus Status);
