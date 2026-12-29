using Payment.Domain.PriceAlertLists;

namespace Payment.Application.PriceAlertLists;

public interface IPriceAlertListRepository
{
    Task<PriceAlertList?> GetByBuyerAsync(Guid buyerId);
    // Lists with an active alert for one of the products, or with one that was triggered but not yet notified.
    Task<List<PriceAlertList>> GetForPriceDropAsync(IReadOnlyCollection<Guid> productIds);
    void Add(PriceAlertList list);
}
