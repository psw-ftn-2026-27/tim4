using Microsoft.EntityFrameworkCore;
using Payment.Application.PriceAlertLists;
using Payment.Domain.PriceAlertLists;

namespace Payment.Infrastructure.Persistence.PriceAlertLists;

internal sealed class PriceAlertListRepository : IPriceAlertListRepository
{
    private readonly PaymentDbContext _context;

    public PriceAlertListRepository(PaymentDbContext context)
    {
        _context = context;
    }

    public Task<PriceAlertList?> GetByBuyerAsync(Guid buyerId) => _context.PriceAlertLists
        .Include(list => list.Alerts)
        .SingleOrDefaultAsync(list => list.BuyerId == buyerId);

    public Task<List<PriceAlertList>> GetWithActiveAlertsForProductsAsync(IReadOnlyCollection<Guid> productIds) =>
        _context.PriceAlertLists
            .Include(list => list.Alerts)
            .Where(list => list.Alerts.Any(alert =>
                alert.Status == PriceAlertStatus.Active && productIds.Contains(alert.ProductId)))
            .ToListAsync();

    public void Add(PriceAlertList list) => _context.PriceAlertLists.Add(list);
}
