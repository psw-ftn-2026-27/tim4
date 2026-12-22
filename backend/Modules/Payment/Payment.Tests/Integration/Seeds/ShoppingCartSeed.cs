using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class ShoppingCartSeed
{
    public static readonly Guid FreeBuyer = Guid.Parse("20000000-0000-0000-0000-000000000003");
    public static readonly Guid MultiBuyer = Guid.Parse("20000000-0000-0000-0000-000000000005");
    public static readonly Guid CouponBuyer = Guid.Parse("20000000-0000-0000-0000-000000000007");
    public static readonly Guid ExpiredCouponBuyer = Guid.Parse("20000000-0000-0000-0000-000000000008");
    public static readonly Guid DiscountBuyer = Guid.Parse("20000000-0000-0000-0000-000000000017");
    public static readonly Guid FinishedDiscountBuyer = Guid.Parse("20000000-0000-0000-0000-000000000018");
    public static readonly Guid TwoDiscountsBuyer = Guid.Parse("20000000-0000-0000-0000-000000000019");
    public static readonly ShoppingCart Ready;
    public static readonly ShoppingCart Repurchase;
    public static readonly ShoppingCart TooExpensive;
    public static readonly ShoppingCart Free;
    public static readonly ShoppingCart MultipleItems;
    public static readonly ShoppingCart Unprepared;
    public static readonly ShoppingCart WithCoupon;
    public static readonly ShoppingCart WithCouponExpiredAfterApplying;
    public static readonly ShoppingCart WithUsableGiftCard;
    public static readonly ShoppingCart WithGiftCard;
    public static readonly ShoppingCart WithGiftCardExpiredAfterApplying;
    public static readonly ShoppingCart WithActiveDiscount;
    public static readonly ShoppingCart WithFinishedDiscount;
    public static readonly ShoppingCart WithFinishedAndActiveDiscount;
    public static readonly ShoppingCart[] All;

    static ShoppingCartSeed()
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        Repurchase = new ShoppingCart(PurchaseSeed.RefundedBuyer);
        Repurchase.Add(ProductSeed.ExistingOffer, [], now);
        Repurchase.PrepareCheckout([ProductSeed.ExistingOffer], [], now);
        Ready = new ShoppingCart(WellKnownUsers.Explorer);
        Ready.Add(ProductSeed.CartOffer, [], now);
        Ready.PrepareCheckout([ProductSeed.CartOffer], [], now);
        TooExpensive = new ShoppingCart(WellKnownUsers.SecondExplorer);
        TooExpensive.Add(ProductSeed.ExpensiveOffer, [DiscountSeed.ExplorerActive], now);
        TooExpensive.PrepareCheckout([ProductSeed.ExpensiveOffer], [DiscountSeed.ExplorerActive], now);
        Free = new ShoppingCart(FreeBuyer);
        Free.Add(ProductSeed.FreeOffer, [], now);
        Free.PrepareCheckout([ProductSeed.FreeOffer], [], now);
        MultipleItems = new ShoppingCart(MultiBuyer);
        MultipleItems.Add(ProductSeed.CartOffer, [], now);
        MultipleItems.Add(ProductSeed.ExistingOffer, [], now);
        MultipleItems.PrepareCheckout([ProductSeed.CartOffer, ProductSeed.ExistingOffer], [], now);
        Unprepared = new ShoppingCart(Guid.Parse("20000000-0000-0000-0000-000000000006"));
        Unprepared.Add(ProductSeed.ExpensiveOffer, [], now);
        WithCoupon = new ShoppingCart(CouponBuyer);
        WithCoupon.Add(ProductSeed.ExpensiveOffer, [DiscountSeed.ExplorerActive], now);
        var couponCheckout = WithCoupon.PrepareCheckout([ProductSeed.ExpensiveOffer], [DiscountSeed.ExplorerActive], now);
        new Purchasing().ApplyCoupon(WithCoupon, couponCheckout, CouponSeed.ExplorerForExpensiveOffer, [], today);
        WithCouponExpiredAfterApplying = new ShoppingCart(ExpiredCouponBuyer);
        WithCouponExpiredAfterApplying.Add(ProductSeed.ExpensiveOffer, [DiscountSeed.ExplorerActive], now);
        var expiredCheckout = WithCouponExpiredAfterApplying.PrepareCheckout([ProductSeed.ExpensiveOffer],
            [DiscountSeed.ExplorerActive], now);
        new Purchasing().ApplyCoupon(WithCouponExpiredAfterApplying, expiredCheckout,
            CouponSeed.ExplorerExpiredYesterday, [], today.AddDays(-1));
        WithUsableGiftCard = new ShoppingCart(GiftCardSeed.FreeGiftCardBuyer);
        WithUsableGiftCard.Add(ProductSeed.CartOffer, [], now);
        WithUsableGiftCard.PrepareCheckout([ProductSeed.CartOffer], [], now);
        WithGiftCard = new ShoppingCart(GiftCardSeed.AppliedGiftCardBuyer);
        WithGiftCard.Add(ProductSeed.CartOffer, [], now);
        var giftCardCheckout = WithGiftCard.PrepareCheckout([ProductSeed.CartOffer], [], now);
        new Purchasing().UseGiftCard(WithGiftCard, giftCardCheckout, [GiftCardSeed.SmallerThanCartPrice], today);
        WithGiftCardExpiredAfterApplying = new ShoppingCart(GiftCardSeed.ExpiredGiftCardBuyer);
        WithGiftCardExpiredAfterApplying.Add(ProductSeed.ExpensiveOffer, [DiscountSeed.ExplorerActive], now);
        var expiredGiftCardCheckout = WithGiftCardExpiredAfterApplying.PrepareCheckout([ProductSeed.ExpensiveOffer],
            [DiscountSeed.ExplorerActive], now);
        new Purchasing().UseGiftCard(WithGiftCardExpiredAfterApplying, expiredGiftCardCheckout,
            [GiftCardSeed.ExpiredYesterday], today.AddDays(-1));
        WithActiveDiscount = new ShoppingCart(DiscountBuyer);
        WithActiveDiscount.Add(ProductSeed.ExpensiveOffer, [DiscountSeed.ExplorerActive], now);
        WithFinishedDiscount = new ShoppingCart(FinishedDiscountBuyer);
        WithFinishedDiscount.Add(ProductSeed.CartOffer, [DiscountSeed.SecondExplorerFinished], now.AddDays(-1));
        WithFinishedDiscount.PrepareCheckout([ProductSeed.CartOffer], [DiscountSeed.SecondExplorerFinished],
            now.AddDays(-1));
        WithFinishedAndActiveDiscount = new ShoppingCart(TwoDiscountsBuyer);
        WithFinishedAndActiveDiscount.Add(ProductSeed.CartOffer, [DiscountSeed.SecondExplorerFinished], now.AddDays(-1));
        WithFinishedAndActiveDiscount.Add(ProductSeed.ExpensiveOffer, [DiscountSeed.ExplorerActive], now);
        All = [Ready, Repurchase, TooExpensive, Free, MultipleItems, Unprepared, WithCoupon, WithCouponExpiredAfterApplying,
            WithUsableGiftCard, WithGiftCard, WithGiftCardExpiredAfterApplying,
            WithActiveDiscount, WithFinishedDiscount, WithFinishedAndActiveDiscount,
            PurchaseSeed.CompletedCart, PurchaseSeed.CouponCart, PurchaseSeed.GiftCardCart,
            PurchaseSeed.ReviewedOfferCart, PurchaseSeed.ReviewedOffersCart];
    }
}
