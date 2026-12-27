using Payment.Domain.PriceAlertLists;

namespace Payment.Application.PriceAlertLists;

public interface IPriceAlertListRepository
{
    Task<PriceAlertList?> GetByBuyerAsync(Guid buyerId);
    Task<List<PriceAlertList>> GetWithActiveAlertsForProductsAsync(IReadOnlyCollection<Guid> productIds);
    void Add(PriceAlertList list);
}
