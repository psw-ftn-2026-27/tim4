using Microsoft.EntityFrameworkCore;
using Payment.Application.RefundAnalytics;
using Payment.Domain.Refunds;

namespace Payment.Infrastructure.Persistence.Refunds;

internal sealed class RefundAnalyticsReadRepository : IRefundAnalyticsReadRepository
{
    private readonly PaymentDbContext _context;

    public RefundAnalyticsReadRepository(PaymentDbContext context) { _context = context; }

    public Task<List<RefundObservationDto>> GetSubmittedAsync(DateTime from, DateTime until) =>
        Observations(_context.RefundRequests.Where(request => request.SubmittedAt >= from && request.SubmittedAt < until)).ToListAsync();

    public Task<List<RefundObservationDto>> GetRiskRequestsAsync(Guid buyerId, DateTime from, DateTime until)
    {
        var buyerItemIds = _context.RefundRequests.Where(request => request.BuyerId == buyerId
            && request.SubmittedAt >= from && request.SubmittedAt < until).Select(request => request.PurchaseItemId);
        var relevantEntities = _context.Purchases.SelectMany(purchase => purchase.Items)
            .Where(item => buyerItemIds.Contains(item.Id)).Select(item => item.EntityId);
        var relatedItemIds = _context.Purchases.SelectMany(purchase => purchase.Items)
            .Where(item => relevantEntities.Contains(item.EntityId)).Select(item => item.Id);
        return Observations(_context.RefundRequests.Where(request => request.SubmittedAt >= from && request.SubmittedAt < until
            && (request.BuyerId == buyerId || relatedItemIds.Contains(request.PurchaseItemId)))).ToListAsync();
    }

    public Task<List<RefundPurchaseObservationDto>> GetPaidItemsAsync(Guid buyerId, DateTime from, DateTime until) =>
        _context.Purchases.Where(purchase => purchase.UserId == buyerId && purchase.PurchasedAt >= from && purchase.PurchasedAt < until)
            .SelectMany(purchase => purchase.Items.Where(item => item.Price > 0)
                .Select(item => new RefundPurchaseObservationDto(item.Id, purchase.PurchasedAt))).ToListAsync();

    private IQueryable<RefundObservationDto> Observations(IQueryable<RefundRequest> requests) =>
        from request in requests.AsNoTracking()
        from purchase in _context.Purchases.Where(purchase => purchase.Id == request.PurchaseId)
        from item in purchase.Items
        where item.Id == request.PurchaseItemId
        select new RefundObservationDto(request.Id, request.BuyerId, request.PurchaseItemId, item.EntityId,
            request.Reason, request.Status, item.Price, request.SubmittedAt, request.DecidedAt);
}
