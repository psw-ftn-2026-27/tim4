using Payment.Application.CustomerRefunds;
using Shared.Domain;
using Payment.Application.RefundAdministration;

namespace Payment.Application.Refunds;

public interface IRefundRequestReadRepository
{
    Task<RefundFormDto?> GetFormAsync(Guid userId, Guid purchaseId, Guid itemId, DateTime now);
    Task<PageResult<RefundSummaryDto>> GetByBuyerAsync(Guid userId, int page, int pageSize);
    Task<RefundRequestDto?> GetOwnedAsync(Guid userId, Guid requestId);
    Task<RefundRequestDto?> GetByIdAsync(Guid requestId);
    Task<PageResult<AdminRefundSummaryDto>> GetAllAsync(int page, int pageSize);
}
