using Payment.Domain.Coupons;
using Payment.Domain.Discounts;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Purchases;

public sealed class Purchasing
{
    public void AddToCart(ShoppingCart cart, Product product, IReadOnlyCollection<Discount> discounts,
        IReadOnlyCollection<Purchase> existingPurchases, DateTime now)
    {
        EnsureNotOwned(cart.UserId, [product.EntityId], existingPurchases);
        cart.Add(product, discounts, now);
    }

    public void EnsureNotCompleted(Purchase? completed)
    {
        if (completed is not null) throw new DomainException("Ova kupovina je već završena.");
    }

    public void ApplyCoupon(ShoppingCart cart, Guid checkoutId, Coupon coupon,
        IReadOnlyCollection<Purchase> existingPurchases, DateOnly today)
    {
        cart.EnsureCheckout(checkoutId);
        EnsureCouponUsable(cart.UserId, coupon, existingPurchases, today);
        var item = coupon.AppliesTo(cart.Items);
        cart.ApplyCoupon(checkoutId, new AppliedCoupon(coupon, item.ProductId, coupon.DiscountFor(item.Price)));
    }

    // The buyer only marks that a gift card should be used; the system picks which one.
    public void UseGiftCard(ShoppingCart cart, Guid checkoutId, IReadOnlyCollection<GiftCard> buyerGiftCards,
        DateOnly today)
    {
        cart.EnsureCheckout(checkoutId);
        var giftCard = GiftCard.FirstToExpire(buyerGiftCards, cart.UserId, today)
            ?? throw new DomainException("Nemaš važeću poklon karticu.");
        cart.ApplyGiftCard(checkoutId, new AppliedGiftCard(giftCard));
    }

    public Purchase Complete(ShoppingCart cart, Wallet wallet, Guid checkoutId, Coupon? coupon, GiftCard? giftCard,
        long seenTotal, IReadOnlyCollection<Purchase> existingPurchases, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        cart.EnsureCheckout(checkoutId);
        EnsureNotOwned(cart.UserId, cart.Items.Select(item => item.EntityId), existingPurchases);
        if (cart.UserId != wallet.UserId) throw new DomainException("Novčanik mora da pripada vlasniku korpe.");
        EnsureAppliedCouponUsable(cart, coupon, existingPurchases, today);
        EnsureAppliedGiftCardUsable(cart, giftCard, today);
        cart.EnsureTotalToPay(seenTotal);
        var purchase = new Purchase(cart.UserId, checkoutId, cart.Items, cart.AppliedCoupon, cart.AppliedGiftCard,
            cart.GiftCardDiscount, now);
        wallet.Pay(purchase.Id, purchase.Items.Select(item => new PurchasePayment(item.EntityId, item.Price)).ToList(), now);
        if (cart.AppliedGiftCard is not null) giftCard!.Redeem(cart.UserId, purchase.Id, today);
        cart.CompleteCheckout(checkoutId);
        return purchase;
    }

    private static void EnsureAppliedGiftCardUsable(ShoppingCart cart, GiftCard? giftCard, DateOnly today)
    {
        if (cart.AppliedGiftCard is null) return;
        if (giftCard is null || giftCard.Id != cart.AppliedGiftCard.GiftCardId)
            throw new DomainException("Poklon kartica više ne važi.");
        giftCard.EnsureUsableBy(cart.UserId, today);
    }

    private static void EnsureAppliedCouponUsable(ShoppingCart cart, Coupon? coupon,
        IReadOnlyCollection<Purchase> existingPurchases, DateOnly today)
    {
        if (cart.AppliedCoupon is null) return;
        if (coupon is null || coupon.Id != cart.AppliedCoupon.CouponId)
            throw new DomainException("Primenjeni kupon više ne važi.");
        EnsureCouponUsable(cart.UserId, coupon, existingPurchases, today);
    }

    private static void EnsureCouponUsable(Guid userId, Coupon coupon, IReadOnlyCollection<Purchase> purchases,
        DateOnly today)
    {
        if (!coupon.IsValidOn(today)) throw new DomainException("Kupon je istekao.");
        if (purchases.Any(purchase => purchase.UserId == userId && purchase.AppliedCoupon?.CouponId == coupon.Id))
            throw new DomainException("Već ste iskoristili ovaj kupon.");
    }

    private static void EnsureNotOwned(Guid userId, IEnumerable<Guid> entityIds, IReadOnlyCollection<Purchase> purchases)
    {
        if (purchases.Where(purchase => purchase.UserId == userId).SelectMany(purchase => purchase.Items)
            .Any(item => !item.Refunded && entityIds.Contains(item.EntityId)))
            throw new DomainException("Već si kupio ovaj proizvod.");
    }
}
