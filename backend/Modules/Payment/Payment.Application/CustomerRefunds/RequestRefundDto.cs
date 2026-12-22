using Payment.Domain.Refunds;

namespace Payment.Application.CustomerRefunds;

public sealed record RequestRefundDto(Guid PurchaseId, Guid PurchaseItemId, RefundReason Reason, string Description);
