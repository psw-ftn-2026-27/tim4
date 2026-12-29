using Microsoft.EntityFrameworkCore;
using Payment.Application.PriceAlerts;
using Payment.Application.PriceHistory;

namespace Payment.Infrastructure.Persistence.PriceHistory;

internal sealed class PriceHistoryEntryReadRepository : IPriceHistoryEntryReadRepository
{
    private readonly PaymentDbContext _context;

    public PriceHistoryEntryReadRepository(PaymentDbContext context)
    {
        _context = context;
    }

    public async Task<Dictionary<Guid, List<PriceHistoryPointDto>>> GetByProductIdsSinceAsync(
        IReadOnlyCollection<Guid> productIds, DateTime since)
    {
        var entries = await _context.PriceHistoryEntries
            .Where(entry => productIds.Contains(entry.ProductId) && entry.RecordedAt >= since)
            .OrderBy(entry => entry.RecordedAt).ThenBy(entry => entry.Id)
            .Select(entry => new
            {
                entry.ProductId,
                Point = new PriceHistoryPointDto(entry.RecordedAt, entry.RegularPrice, entry.EffectivePrice,
                    entry.DiscountPercent, entry.Reason)
            })
            .ToListAsync();

        return productIds.ToDictionary(productId => productId, productId => entries
            .Where(entry => entry.ProductId == productId).Select(entry => entry.Point).ToList());
    }
}
