using Payment.Domain.PriceHistory;

namespace Payment.Application.PriceHistory;

public interface IPriceHistoryEntryRepository
{
    Task<bool> IsDiscountRecordedAsync(Guid discountId, PriceChangeReason reason);
    void Add(PriceHistoryEntry entry);
}
