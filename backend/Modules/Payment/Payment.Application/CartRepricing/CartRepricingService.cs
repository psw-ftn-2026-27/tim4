using Notifications.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlertLists;
using Payment.Application.PriceHistory;
using Payment.Application.Products;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Discounts;
using Payment.Domain.PriceAlertLists;
using Payment.Domain.PriceHistory;
using Payment.Domain.Products;

namespace Payment.Application.CartRepricing;

public sealed class CartRepricingService
{
    private readonly IDiscountRepository _discounts;
    private readonly IShoppingCartRepository _carts;
    private readonly IProductRepository _products;
    private readonly IPriceAlertListRepository _priceAlertLists;
    private readonly IPriceHistoryEntryRepository _priceHistory;
    private readonly PriceAlertSetting _priceAlertSetting;
    private readonly INotificationsApi _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public CartRepricingService(IDiscountRepository discounts, IShoppingCartRepository carts,
        IProductRepository products, IPriceAlertListRepository priceAlertLists,
        IPriceHistoryEntryRepository priceHistory, PriceAlertSetting priceAlertSetting,
        INotificationsApi notifications, IUnitOfWork unitOfWork)
    {
        _discounts = discounts;
        _carts = carts;
        _products = products;
        _priceAlertLists = priceAlertLists;
        _priceHistory = priceHistory;
        _priceAlertSetting = priceAlertSetting;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    // Started only by a job, so a discount that no longer exists is not an error: there is nothing to recalculate.
    public async Task StartDiscountAsync(Guid discountId)
    {
        var discount = await _discounts.GetByIdAsync(discountId);
        if (discount is null) return;

        var now = DateTime.UtcNow;
        await RecalculateCartsAsync(discount, now);
        var prices = await RecordPricesAsync(discount, PriceChangeReason.DiscountStarted, now);
        var lists = await _priceAlertLists.GetWithActiveAlertsForProductsAsync(discount.ProductIds);
        var toNotify = new List<(Guid BuyerId, Product Product, long Price)>();
        foreach (var (product, price) in prices)
        {
            foreach (var list in lists)
            {
                if (list.DeactivateForPriceDrop(product.Id, price)) toNotify.Add((list.BuyerId, product, price));
            }
        }
        await _unitOfWork.SaveChangesAsync();

        foreach (var (buyerId, product, price) in toNotify)
        {
            await _notifications.SendAsync(buyerId, NotificationType.Payment, "Cena je pala",
                $"Proizvod „{product.Name}“ sada košta {price} EC, manje od cene koju ste zadali.",
                $"/exploration/tours/{product.EntityId}");
        }
    }

    // Also runs when the owner ends the discount early, because that moves this job to the moment of ending.
    public async Task EndDiscountAsync(Guid discountId)
    {
        var discount = await _discounts.GetByIdAsync(discountId);
        if (discount is null) return;

        var now = DateTime.UtcNow;
        await RecalculateCartsAsync(discount, now);
        await RecordPricesAsync(discount, PriceChangeReason.DiscountEnded, now);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task RecalculateCartsAsync(Discount discount, DateTime now)
    {
        var carts = await _carts.GetByProductIdsAsync(discount.ProductIds);
        // The discounts of every product in these carts, so recalculating one discount keeps the others.
        var productIds = carts.SelectMany(cart => cart.Items).Select(item => item.ProductId).Distinct().ToList();
        var discounts = await _discounts.GetByProductIdsAsync(productIds);
        foreach (var cart in carts) cart.UpdateDiscounts(discounts, now);
    }

    // Records the current price of every product of the discount and returns it.
    private async Task<List<(Product Product, long Price)>> RecordPricesAsync(Discount discount,
        PriceChangeReason reason, DateTime now)
    {
        var products = await _products.GetByIdsAsync(discount.ProductIds);
        var discounts = await _discounts.GetByProductIdsAsync(discount.ProductIds);
        var prices = new List<(Product Product, long Price)>();
        foreach (var product in products)
        {
            var activeDiscount = _priceAlertSetting.FindActiveDiscount(product, discounts, now);
            var price = _priceAlertSetting.CalculateEffectivePrice(product, activeDiscount);
            _priceHistory.Add(new PriceHistoryEntry(product.Id, product.Price, price, activeDiscount?.Percent,
                reason, now));
            prices.Add((product, price));
        }
        return prices;
    }
}
