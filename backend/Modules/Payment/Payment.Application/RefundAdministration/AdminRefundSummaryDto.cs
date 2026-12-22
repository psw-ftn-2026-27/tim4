using Payment.Application.Refunds;

namespace Payment.Application.RefundAdministration;

public sealed record AdminRefundSummaryDto(RefundSummaryDto Request, Guid BuyerId, string? BuyerEmail);
