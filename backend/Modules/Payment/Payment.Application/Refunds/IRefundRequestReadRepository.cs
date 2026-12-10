using Payment.Application.Refund;
using Shared.Domain;

namespace Payment.Application.Refunds;

public interface IRefundRequestReadRepository
{
    Task<RefundFormDto?> GetFormAsync(Guid userId, Guid purchaseId, Guid itemId, DateTime now);
    Task<PageResult<RefundSummaryDto>> GetByBuyerAsync(Guid userId, int page, int pageSize);
    Task<RefundRequestDto?> GetOwnedAsync(Guid userId, Guid requestId);
}
