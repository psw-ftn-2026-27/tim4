using Microsoft.EntityFrameworkCore;
using Payment.Application.PriceHistory;
using Payment.Domain.PriceHistory;

namespace Payment.Infrastructure.Persistence.PriceHistory;

internal sealed class PriceHistoryEntryRepository : IPriceHistoryEntryRepository
{
    private readonly PaymentDbContext _context;

    public PriceHistoryEntryRepository(PaymentDbContext context)
    {
        _context = context;
    }

    public Task<bool> IsDiscountRecordedAsync(Guid discountId, PriceChangeReason reason) =>
        _context.PriceHistoryEntries.AnyAsync(entry => entry.DiscountId == discountId && entry.Reason == reason);

    public void Add(PriceHistoryEntry entry) => _context.PriceHistoryEntries.Add(entry);
}
