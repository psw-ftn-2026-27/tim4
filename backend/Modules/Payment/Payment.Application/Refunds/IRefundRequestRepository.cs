using Payment.Domain.Refunds;

namespace Payment.Application.Refunds;

public interface IRefundRequestRepository
{
    Task<RefundRequest?> GetByIdAsync(Guid requestId);
    Task<RefundRequest?> GetOwnedAsync(Guid userId, Guid requestId);
    Task<List<RefundRequest>> GetByItemAsync(Guid itemId);
    void Add(RefundRequest request);
}
