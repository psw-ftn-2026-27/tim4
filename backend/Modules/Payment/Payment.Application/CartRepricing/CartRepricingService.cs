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
using Payment.Domain.ShoppingCarts;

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
        // Each cart is saved and its owner notified before the next one, so a repeated job continues with the
        // carts not saved yet; the cart whose notification failed is not notified again.
        var carts = await _carts.GetByProductIdsAsync(discount.ProductIds);
        var cartDiscounts = await GetDiscountsInCartsAsync(carts);
        foreach (var cart in carts)
        {
            var cheaperItems = cart.UpdateDiscounts(cartDiscounts, now);
            await _unitOfWork.SaveChangesAsync();
            foreach (var item in cheaperItems)
            {
                await _notifications.SendAsync(cart.UserId, NotificationType.Payment, "Proizvod u korpi je na popustu",
                    $"Proizvod „{item.Name}“ iz vaše korpe sada košta {item.Price} EC.", "/payment/cart");
            }
        }

        var prices = await RecordPricesAsync(discount, PriceChangeReason.DiscountStarted, now);
        var lists = await _priceAlertLists.GetForPriceDropAsync(discount.ProductIds);
        foreach (var (product, price) in prices)
        {
            foreach (var list in lists) list.DeactivateForPriceDrop(product.Id, price);
        }
        await _unitOfWork.SaveChangesAsync();

        // Also reaches the buyers a failed earlier attempt of this job did not notify.
        foreach (var list in lists)
        {
            foreach (var alert in list.AlertsAwaitingNotification)
            {
                var (product, price) = prices.SingleOrDefault(entry => entry.Product.Id == alert.ProductId);
                if (product is null) continue;
                await _notifications.SendAsync(list.BuyerId, NotificationType.Payment, "Cena je pala",
                    $"Proizvod „{product.Name}“ sada košta {price} EC, manje od cene koju ste zadali.",
                    $"/exploration/tours/{product.EntityId}");
                list.MarkNotified(alert.Id, now);
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }

    // Also runs when the owner ends the discount early, because that moves this job to the moment of ending.
    public async Task EndDiscountAsync(Guid discountId)
    {
        var discount = await _discounts.GetByIdAsync(discountId);
        if (discount is null) return;

        var now = DateTime.UtcNow;
        var carts = await _carts.GetByProductIdsAsync(discount.ProductIds);
        var cartDiscounts = await GetDiscountsInCartsAsync(carts);
        foreach (var cart in carts) cart.UpdateDiscounts(cartDiscounts, now);
        await RecordPricesAsync(discount, PriceChangeReason.DiscountEnded, now);
        await _unitOfWork.SaveChangesAsync();
    }

    // The discounts of every product in these carts, so recalculating one discount keeps the others.
    private async Task<List<Discount>> GetDiscountsInCartsAsync(List<ShoppingCart> carts)
    {
        var productIds = carts.SelectMany(cart => cart.Items).Select(item => item.ProductId).Distinct().ToList();
        return await _discounts.GetByProductIdsAsync(productIds);
    }

    // Returns the current price of every product of the discount, and records it unless an earlier attempt
    // of the same job already did.
    private async Task<List<(Product Product, long Price)>> RecordPricesAsync(Discount discount,
        PriceChangeReason reason, DateTime now)
    {
        var alreadyRecorded = await _priceHistory.IsDiscountRecordedAsync(discount.Id, reason);
        var products = await _products.GetByIdsAsync(discount.ProductIds);
        var discounts = await _discounts.GetByProductIdsAsync(discount.ProductIds);
        var prices = new List<(Product Product, long Price)>();
        foreach (var product in products)
        {
            var activeDiscount = _priceAlertSetting.FindActiveDiscount(product, discounts, now);
            var price = _priceAlertSetting.CalculateEffectivePrice(product, activeDiscount);
            if (!alreadyRecorded)
            {
                _priceHistory.Add(new PriceHistoryEntry(product.Id, product.Price, price, activeDiscount?.Percent,
                    reason, now, discount.Id));
            }
            prices.Add((product, price));
        }
        return prices;
    }
}
