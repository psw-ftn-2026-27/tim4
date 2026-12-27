using Payment.Application.PriceAlerts;

namespace Payment.Application.PriceAlertLists;

public interface IPriceAlertListReadRepository
{
    Task<List<ActivePriceAlertDto>> GetActiveAlertsAsync(Guid buyerId);
    Task<ActivePriceAlertDto?> GetActiveAlertAsync(Guid buyerId, Guid productId);
}
