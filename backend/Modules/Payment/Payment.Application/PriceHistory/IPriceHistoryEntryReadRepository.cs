using Payment.Application.PriceAlerts;

namespace Payment.Application.PriceHistory;

public interface IPriceHistoryEntryReadRepository
{
    // Every requested product has a list, oldest entry first; it is empty when nothing was recorded since then.
    Task<Dictionary<Guid, List<PriceHistoryPointDto>>> GetByProductIdsSinceAsync(IReadOnlyCollection<Guid> productIds,
        DateTime since);
}
