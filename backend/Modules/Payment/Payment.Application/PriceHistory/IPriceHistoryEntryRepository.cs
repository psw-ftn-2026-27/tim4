using Payment.Domain.PriceHistory;

namespace Payment.Application.PriceHistory;

public interface IPriceHistoryEntryRepository
{
    void Add(PriceHistoryEntry entry);
}
