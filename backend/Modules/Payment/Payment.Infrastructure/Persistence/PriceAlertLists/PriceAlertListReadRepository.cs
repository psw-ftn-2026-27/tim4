using Microsoft.EntityFrameworkCore;
using Payment.Application.PriceAlertLists;
using Payment.Application.PriceAlerts;
using Payment.Domain.PriceAlertLists;

namespace Payment.Infrastructure.Persistence.PriceAlertLists;

internal sealed class PriceAlertListReadRepository : IPriceAlertListReadRepository
{
    private readonly PaymentDbContext _context;

    public PriceAlertListReadRepository(PaymentDbContext context)
    {
        _context = context;
    }

    public Task<List<ActivePriceAlertDto>> GetActiveAlertsAsync(Guid buyerId) => _context.PriceAlertLists
        .Where(list => list.BuyerId == buyerId)
        .SelectMany(list => list.Alerts)
        .Where(alert => alert.Status == PriceAlertStatus.Active)
        .Select(alert => new ActivePriceAlertDto(alert.Id, alert.ProductId, alert.TargetPrice))
        .ToListAsync();

    public Task<ActivePriceAlertDto?> GetActiveAlertAsync(Guid buyerId, Guid productId) => _context.PriceAlertLists
        .Where(list => list.BuyerId == buyerId)
        .SelectMany(list => list.Alerts)
        .Where(alert => alert.Status == PriceAlertStatus.Active && alert.ProductId == productId)
        .Select(alert => new ActivePriceAlertDto(alert.Id, alert.ProductId, alert.TargetPrice))
        .SingleOrDefaultAsync();
}
