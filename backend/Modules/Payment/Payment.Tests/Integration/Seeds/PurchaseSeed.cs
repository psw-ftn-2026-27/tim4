using Payment.Domain.GiftCards;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class PurchaseSeed
{
    public static readonly Guid Buyer = Guid.Parse("20000000-0000-0000-0000-000000000004");
    public static readonly Guid CouponBuyer = Guid.Parse("20000000-0000-0000-0000-000000000009");
    public static readonly ShoppingCart CompletedCart;
    public static readonly Wallet CompletedWallet;
    public static readonly Purchase Completed;
    public static readonly Purchase CompletedFree;
    public static readonly ShoppingCart CouponCart;
    public static readonly Wallet CouponWallet;
    public static readonly Purchase CompletedWithCoupon;
    public static readonly Guid GiftCardBuyer = Guid.Parse("20000000-0000-0000-0000-000000000015");
    public static readonly Guid GiftCardGiver = Guid.Parse("20000000-0000-0000-0000-000000000016");
    public static readonly Wallet GiftCardGiverWallet;
    public static readonly GiftCard RedeemedGiftCard;
    public static readonly ShoppingCart GiftCardCart;
    public static readonly Wallet GiftCardWallet;
    public static readonly Purchase CompletedWithGiftCard;
    public static readonly Guid ReviewedOfferBuyer = Guid.Parse("20000000-0000-0000-0000-000000000017");
    public static readonly Guid ReviewedOffersBuyer = Guid.Parse("20000000-0000-0000-0000-000000000018");
    public static readonly ShoppingCart ReviewedOfferCart;
    public static readonly Wallet ReviewedOfferWallet;
    public static readonly Purchase CompletedBeforeDiscount;
    public static readonly Purchase CompletedDuringDiscountWithCoupon;
    public static readonly ShoppingCart ReviewedOffersCart;
    public static readonly Wallet ReviewedOffersWallet;
    public static readonly Purchase CompletedDuringDiscount;
    public static readonly Purchase[] All;

    static PurchaseSeed()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()).UtcDateTime;
        CompletedCart = new ShoppingCart(Buyer);
        CompletedCart.Add(ProductSeed.ExistingOffer);
        var checkout = CompletedCart.PrepareCheckout([ProductSeed.ExistingOffer]);
        CompletedWallet = new Wallet(Buyer);
        CompletedWallet.Credit(100, WellKnownUsers.Administrator, now.AddHours(-1));
        Completed = new Purchasing().Complete(CompletedCart, CompletedWallet, checkout, null, null, CompletedCart.TotalToPay, [], now);
        CompletedCart.Add(ProductSeed.FreeOffer);
        var freeCheckout = CompletedCart.PrepareCheckout([ProductSeed.FreeOffer]);
        CompletedFree = new Purchasing().Complete(CompletedCart, CompletedWallet, freeCheckout, null, null, CompletedCart.TotalToPay,
            [Completed], now);
        var today = DateOnly.FromDateTime(now);
        CouponCart = new ShoppingCart(CouponBuyer);
        CouponCart.Add(ProductSeed.CartOffer);
        var couponCheckout = CouponCart.PrepareCheckout([ProductSeed.CartOffer]);
        new Purchasing().ApplyCoupon(CouponCart, couponCheckout, CouponSeed.SecondExplorerForAllProducts, [], today);
        CouponWallet = new Wallet(CouponBuyer);
        CouponWallet.Credit(100, WellKnownUsers.Administrator, now.AddHours(-1));
        CompletedWithCoupon = new Purchasing().Complete(CouponCart, CouponWallet, couponCheckout,
            CouponSeed.SecondExplorerForAllProducts, null, CouponCart.TotalToPay, [], now);
        CouponCart.Add(ProductSeed.ExistingOffer);
        CouponCart.Add(ProductSeed.ExpensiveOffer);
        var nextCheckout = CouponCart.PrepareCheckout([ProductSeed.ExistingOffer, ProductSeed.ExpensiveOffer]);
        new Purchasing().ApplyCoupon(CouponCart, nextCheckout, CouponSeed.ExplorerForExpensiveOffer,
            [CompletedWithCoupon], today);
        GiftCardGiverWallet = new Wallet(GiftCardGiver);
        GiftCardGiverWallet.Credit(100, WellKnownUsers.Administrator, now.AddHours(-1));
        RedeemedGiftCard = new GiftCardGiving().Give(GiftCardGiverWallet, GiftCardBuyer, 40, "Iskoristi me.",
            now.AddHours(-1));
        GiftCardCart = new ShoppingCart(GiftCardBuyer);
        GiftCardCart.Add(ProductSeed.ExistingOffer);
        GiftCardCart.Add(ProductSeed.CartOffer);
        var giftCardCheckout = GiftCardCart.PrepareCheckout([ProductSeed.ExistingOffer, ProductSeed.CartOffer]);
        new Purchasing().UseGiftCard(GiftCardCart, giftCardCheckout, [RedeemedGiftCard], today);
        GiftCardWallet = new Wallet(GiftCardBuyer);
        GiftCardWallet.Credit(100, WellKnownUsers.Administrator, now.AddHours(-1));
        CompletedWithGiftCard = new Purchasing().Complete(GiftCardCart, GiftCardWallet, giftCardCheckout, null,
            RedeemedGiftCard, GiftCardCart.TotalToPay, [], now);
        ReviewedOfferCart = new ShoppingCart(ReviewedOfferBuyer);
        ReviewedOfferCart.Add(ProductSeed.ReviewedOfferWithShortHistory);
        var checkoutBefore = ReviewedOfferCart.PrepareCheckout([ProductSeed.ReviewedOfferWithShortHistory]);
        ReviewedOfferWallet = new Wallet(ReviewedOfferBuyer);
        ReviewedOfferWallet.Credit(100, WellKnownUsers.Administrator, now.AddDays(-22));
        CompletedBeforeDiscount = new Purchasing().Complete(ReviewedOfferCart, ReviewedOfferWallet, checkoutBefore,
            null, null, ReviewedOfferCart.TotalToPay, [], now.AddDays(-21));
        ReviewedOfferCart.Add(ProductSeed.ReviewedOffer);
        var checkoutWithCoupon = ReviewedOfferCart.PrepareCheckout([ProductSeed.ReviewedOffer]);
        new Purchasing().ApplyCoupon(ReviewedOfferCart, checkoutWithCoupon, CouponSeed.ExplorerExpiringToday,
            [CompletedBeforeDiscount], today.AddDays(-19));
        CompletedDuringDiscountWithCoupon = new Purchasing().Complete(ReviewedOfferCart, ReviewedOfferWallet,
            checkoutWithCoupon, CouponSeed.ExplorerExpiringToday, null, ReviewedOfferCart.TotalToPay,
            [CompletedBeforeDiscount], now.AddDays(-19));
        ReviewedOffersCart = new ShoppingCart(ReviewedOffersBuyer);
        ReviewedOffersCart.Add(ProductSeed.ReviewedOffer);
        ReviewedOffersCart.Add(ProductSeed.ReviewedOfferWithShortHistory);
        var checkoutDuring = ReviewedOffersCart.PrepareCheckout(
            [ProductSeed.ReviewedOffer, ProductSeed.ReviewedOfferWithShortHistory]);
        ReviewedOffersWallet = new Wallet(ReviewedOffersBuyer);
        ReviewedOffersWallet.Credit(100, WellKnownUsers.Administrator, now.AddDays(-22));
        CompletedDuringDiscount = new Purchasing().Complete(ReviewedOffersCart, ReviewedOffersWallet, checkoutDuring,
            null, null, ReviewedOffersCart.TotalToPay, [], now.AddDays(-18));
        All = [Completed, CompletedFree, CompletedWithCoupon, CompletedWithGiftCard, CompletedBeforeDiscount,
            CompletedDuringDiscountWithCoupon, CompletedDuringDiscount];
    }
}
