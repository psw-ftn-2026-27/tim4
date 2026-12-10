using Payment.Domain.Refunds;

namespace Payment.Application.Refund;

public sealed record RequestRefundDto(Guid PurchaseId, Guid PurchaseItemId, RefundReason Reason, string Description);
