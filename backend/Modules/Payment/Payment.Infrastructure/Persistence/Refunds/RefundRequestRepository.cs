using Microsoft.EntityFrameworkCore;
using Payment.Application.Refunds;
using Payment.Domain.Refunds;

namespace Payment.Infrastructure.Persistence.Refunds;

internal sealed class RefundRequestRepository : IRefundRequestRepository
{
    private readonly PaymentDbContext _context;

    public RefundRequestRepository(PaymentDbContext context) { _context = context; }

    public Task<RefundRequest?> GetByIdAsync(Guid requestId) => _context.RefundRequests
        .Include(request => request.Messages).SingleOrDefaultAsync(request => request.Id == requestId);

    public Task<RefundRequest?> GetOwnedAsync(Guid userId, Guid requestId) => _context.RefundRequests
        .Include(request => request.Messages)
        .SingleOrDefaultAsync(request => request.Id == requestId && request.BuyerId == userId);

    public Task<List<RefundRequest>> GetByItemAsync(Guid itemId) => _context.RefundRequests
        .Where(request => request.PurchaseItemId == itemId).ToListAsync();

    public void Add(RefundRequest request) => _context.RefundRequests.Add(request);
}
