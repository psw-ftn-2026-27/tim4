using Payment.Application.Refunds;
using Payment.Application.Refund;

namespace Payment.Application.RefundAdministration;

public sealed record AdminRefundSummaryDto(RefundSummaryDto Request, Guid BuyerId, string? BuyerEmail);
