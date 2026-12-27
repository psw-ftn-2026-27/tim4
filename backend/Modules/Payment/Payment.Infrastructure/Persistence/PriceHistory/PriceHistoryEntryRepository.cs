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

    public void Add(PriceHistoryEntry entry) => _context.PriceHistoryEntries.Add(entry);
}
