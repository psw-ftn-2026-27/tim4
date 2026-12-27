using Payment.Application.Discounts;
using Payment.Application.PriceAlertLists;
using Payment.Application.PriceHistory;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Domain.Discounts;
using Payment.Domain.PriceAlertLists;

namespace Payment.Application.PriceAlerts;

public sealed class PriceAlertsQueries
{
    public const int HistoryDays = 90;

    private readonly IPriceAlertListReadRepository _alertReads;
    private readonly IPriceHistoryEntryReadRepository _historyReads;
    private readonly IPurchaseReadRepository _purchaseReads;
    private readonly IProductRepository _products;
    private readonly IDiscountRepository _discounts;
    private readonly PriceAlertSetting _priceAlertSetting;

    public PriceAlertsQueries(IPriceAlertListReadRepository alertReads, IPriceHistoryEntryReadRepository historyReads,
        IPurchaseReadRepository purchaseReads, IProductRepository products, IDiscountRepository discounts,
        PriceAlertSetting priceAlertSetting)
    {
        _alertReads = alertReads;
        _historyReads = historyReads;
        _purchaseReads = purchaseReads;
        _products = products;
        _discounts = discounts;
        _priceAlertSetting = priceAlertSetting;
    }

    public async Task<PriceAlertFormDto> GetFormAsync(Guid buyerId, Guid entityId)
    {
        var product = await _products.GetByEntityIdAsync(entityId);
        var ownsProduct = await _purchaseReads.HasPurchasedAsync(buyerId, entityId);
        var reason = _priceAlertSetting.UnavailableReason(buyerId, product, ownsProduct);
        if (product is null) return new PriceAlertFormDto(entityId, null, null, null, reason);

        var discounts = await _discounts.GetByProductIdsAsync([product.Id]);
        var activeDiscount = _priceAlertSetting.FindActiveDiscount(product, discounts, DateTime.UtcNow);
        return new PriceAlertFormDto(entityId, product.Name,
            _priceAlertSetting.CalculateEffectivePrice(product, activeDiscount),
            await _alertReads.GetActiveAlertAsync(buyerId, product.Id), reason);
    }

    // At most ten active alerts, so the list is not paged. The current price comes from the discount itself,
    // so it is the price the cart charges.
    public async Task<List<PriceAlertDto>> GetMyAlertsAsync(Guid buyerId)
    {
        var alerts = await _alertReads.GetActiveAlertsAsync(buyerId);
        var productIds = alerts.Select(alert => alert.ProductId).Distinct().ToList();
        var products = await _products.GetByIdsAsync(productIds);
        var discounts = await _discounts.GetByProductIdsAsync(productIds);
        var now = DateTime.UtcNow;
        var firstDay = DateOnly.FromDateTime(now).AddDays(-HistoryDays);
        var history = await _historyReads.GetByProductIdsSinceAsync(productIds,
            firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

        return alerts.Select(alert =>
            {
                var product = products.Single(product => product.Id == alert.ProductId);
                var currentPrice = _priceAlertSetting.CalculateEffectivePrice(product,
                    _priceAlertSetting.FindActiveDiscount(product, discounts, now));
                return new PriceAlertDto(alert.Id, product.EntityId, product.Name, currentPrice, alert.TargetPrice,
                    currentPrice - alert.TargetPrice, history[product.Id],
                    GetDiscountPeriods(product.Id, discounts, firstDay, now));
            })
            .OrderBy(alert => alert.Difference).ThenBy(alert => alert.ProductName)
            .ToList();
    }

    // The discounts that already started and still took the product on one of the shown days.
    private static List<DiscountPeriodDto> GetDiscountPeriods(Guid productId, IReadOnlyCollection<Discount> discounts,
        DateOnly firstDay, DateTime now) => discounts
        .Where(discount => discount.ProductIds.Contains(productId)
            && discount.StatusAt(now) != DiscountStatus.Scheduled
            && discount.GetOccupiedPeriod().LastDay >= firstDay)
        .Select(discount => discount.GetOccupiedPeriod())
        .OrderBy(period => period.FirstDay)
        .Select(period => new DiscountPeriodDto(period.FirstDay, period.LastDay))
        .ToList();
}
