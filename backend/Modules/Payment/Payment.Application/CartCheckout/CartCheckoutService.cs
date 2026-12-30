using Notifications.Contracts;
using Payment.Application.Coupons;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.PriceAlertLists;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Application.ShoppingCarts;
using Payment.Application.Wallets;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Purchases;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Payment.Domain.ShoppingCarts;

namespace Payment.Application.CartCheckout;

public sealed class CartCheckoutService
{
    private readonly IShoppingCartRepository _carts;
    private readonly IProductRepository _products;
    private readonly IDiscountRepository _discounts;
    private readonly IPurchaseRepository _purchases;
    private readonly IWalletRepository _wallets;
    private readonly ICouponRepository _coupons;
    private readonly IGiftCardRepository _giftCards;
    private readonly IPriceAlertListRepository _priceAlertLists;
    private readonly Purchasing _purchasing;
    private readonly INotificationsApi _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public CartCheckoutService(IShoppingCartRepository carts, IProductRepository products,
        IDiscountRepository discounts, IPurchaseRepository purchases, IWalletRepository wallets,
        ICouponRepository coupons, IGiftCardRepository giftCards, IPriceAlertListRepository priceAlertLists,
        Purchasing purchasing, INotificationsApi notifications, IUnitOfWork unitOfWork)
    {
        _carts = carts;
        _products = products;
        _discounts = discounts;
        _purchases = purchases;
        _wallets = wallets;
        _coupons = coupons;
        _giftCards = giftCards;
        _priceAlertLists = priceAlertLists;
        _purchasing = purchasing;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task AddToCartAsync(Guid userId, AddToCartDto dto)
    {
        var product = await _products.GetByEntityIdAsync(dto.EntityId)
            ?? throw new NotFoundException("Proizvod ne postoji.");
        var cart = await _carts.GetByUserIdAsync(userId);
        if (cart is null)
        {
            cart = new ShoppingCart(userId);
            _carts.Add(cart);
        }
        var owned = await _purchases.GetByContentAsync(userId, [product.EntityId]);
        var discounts = await _discounts.GetByProductIdsAsync([product.Id]);
        _purchasing.AddToCart(cart, product, discounts, owned, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveCartItemAsync(Guid userId, Guid itemId)
    {
        var cart = await GetCartAsync(userId);
        cart.Remove(itemId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<Guid> PrepareCartCheckoutAsync(Guid userId)
    {
        var cart = await GetCartAsync(userId);
        var productIds = cart.Items.Select(item => item.ProductId).ToList();
        var products = await _products.GetByIdsAsync(productIds);
        var discounts = await _discounts.GetByProductIdsAsync(productIds);
        var checkoutId = cart.PrepareCheckout(products, discounts, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
        return checkoutId;
    }

    public async Task ApplyCouponAsync(Guid userId, Guid checkoutId, ApplyCouponDto dto)
    {
        var cart = await GetCartAsync(userId);
        var coupon = await _coupons.GetByCodeAsync(CouponCode.Normalize(dto.Code))
            ?? throw new NotFoundException("Kod kupona ne postoji.");
        var used = await _purchases.GetByCouponAsync(userId, coupon.Id);
        _purchasing.ApplyCoupon(cart, checkoutId, coupon, used, DateOnly.FromDateTime(DateTime.UtcNow));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveCouponAsync(Guid userId, Guid checkoutId)
    {
        var cart = await GetCartAsync(userId);
        cart.RemoveCoupon(checkoutId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UseGiftCardAsync(Guid userId, Guid checkoutId)
    {
        var cart = await GetCartAsync(userId);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var giftCards = await _giftCards.GetUnredeemedByRecipientAsync(userId, today);
        _purchasing.UseGiftCard(cart, checkoutId, giftCards, today);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveGiftCardAsync(Guid userId, Guid checkoutId)
    {
        var cart = await GetCartAsync(userId);
        cart.RemoveGiftCard(checkoutId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<Guid> ConfirmCartCheckoutAsync(Guid userId, Guid checkoutId, ConfirmCheckoutDto dto)
    {
        var completed = await _purchases.GetByCheckoutAsync(userId, checkoutId);
        _purchasing.EnsureNotCompleted(completed);
        var cart = await GetCartAsync(userId);
        var now = DateTime.UtcNow;
        // The job that reprices the carts may be late or fail, so the prices are brought up to date here too.
        // Saved before the payment on purpose: when the total changed, Complete refuses the payment, and the
        // buyer must see the new total and be able to confirm it. Without a change there is nothing to save.
        cart.UpdateDiscounts(
            await _discounts.GetByProductIdsAsync(cart.Items.Select(item => item.ProductId).ToList()), now);
        await _unitOfWork.SaveChangesAsync();
        var wallet = await _wallets.GetByUserIdAsync(userId);
        if (wallet is null)
        {
            wallet = new Wallet(userId);
            _wallets.Add(wallet);
        }
        var owned = await _purchases.GetByContentAsync(userId, cart.Items.Select(item => item.EntityId).ToList());
        Coupon? coupon = null;
        List<Purchase> couponPurchases = [];
        if (cart.AppliedCoupon is not null)
        {
            coupon = await _coupons.GetByIdAsync(cart.AppliedCoupon.CouponId);
            couponPurchases = await _purchases.GetByCouponAsync(userId, cart.AppliedCoupon.CouponId);
        }
        GiftCard? giftCard = null;
        if (cart.AppliedGiftCard is not null)
            giftCard = await _giftCards.GetByIdAsync(cart.AppliedGiftCard.GiftCardId);
        // Remembered before Complete, because it empties the cart. Without the price: the cart price is before the
        // coupon and the gift card, so it is not what the buyer paid.
        var soldItems = cart.Items.Select(item => new { item.OwnerId, item.Name }).ToList();
        var purchase = _purchasing.Complete(cart, wallet, checkoutId, coupon, giftCard, dto.TotalToPay,
            [.. owned, .. couponPurchases], now);
        _purchases.Add(purchase);
        // The buyer's alerts for the bought products end in the same transaction as the purchase, without a notification.
        var priceAlerts = await _priceAlertLists.GetByBuyerAsync(userId);
        foreach (var item in purchase.Items) priceAlerts?.DeactivateForPurchase(item.ProductId);
        await _unitOfWork.SaveChangesAsync();

        foreach (var item in soldItems)
        {
            await _notifications.SendAsync(item.OwnerId, NotificationType.Payment, "Proizvod je prodat",
                $"Proizvod „{item.Name}“ je kupljen.", null);
        }
        return purchase.Id;
    }

    private async Task<ShoppingCart> GetCartAsync(Guid userId) => await _carts.GetByUserIdAsync(userId)
        ?? throw new NotFoundException("Korpa ne postoji.");
}
