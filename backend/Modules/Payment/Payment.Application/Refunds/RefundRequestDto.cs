using Payment.Domain.Refunds;

namespace Payment.Application.Refunds;

public sealed record RefundRequestDto(Guid Id, Guid PurchaseId, Guid PurchaseItemId, string Name, long PaidAmount,
    DateTime PurchasedAt, DateTime SubmittedAt, RefundReason Reason, string Description, RefundStatus Status,
    Guid? DecidedBy, DateTime? DecidedAt, string? DecisionExplanation, DateTime ResponseDeadline,
    List<RefundMessageDto> Messages);
