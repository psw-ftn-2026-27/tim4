using Payment.Domain.PriceAlertLists;

namespace Payment.Tests.Integration.Seeds;

internal static class PriceAlertListSeed
{
    public static readonly Guid PriceDropBuyer = Guid.Parse("20000000-0000-0000-0000-000000000030");
    public static readonly Guid DiscountStartBuyer = Guid.Parse("20000000-0000-0000-0000-000000000031");
    public static readonly Guid ListBuyer = Guid.Parse("20000000-0000-0000-0000-000000000032");
    public static readonly PriceAlertList WatchingDiscountOffer;
    public static readonly PriceAlert DiscountOfferBelowPrice;
    public static readonly PriceAlertList WatchingExpensiveOfferBeforeDiscount;
    public static readonly PriceAlert ExpensiveOfferAboveDiscountedPrice;
    public static readonly PriceAlertList WatchingRepurchasedOffer;
    public static readonly PriceAlert RepurchasedOfferBelowPrice;
    public static readonly PriceAlertList WithActiveAndTriggered;
    public static readonly PriceAlert SmallestDifference;
    public static readonly PriceAlert MiddleDifference;
    public static readonly PriceAlert LargestDifference;
    public static readonly PriceAlert Triggered;
    public static readonly PriceAlertList[] All;

    static PriceAlertListSeed()
    {
        var now = DateTime.UtcNow;
        WatchingDiscountOffer = new PriceAlertList(PriceDropBuyer);
        DiscountOfferBelowPrice = WatchingDiscountOffer.SetAlert(ProductSeed.DiscountOffer.Id, 30, 40, now);
        WatchingExpensiveOfferBeforeDiscount = new PriceAlertList(DiscountStartBuyer);
        ExpensiveOfferAboveDiscountedPrice = WatchingExpensiveOfferBeforeDiscount.SetAlert(
            ProductSeed.ExpensiveOffer.Id, 950, 1000, now.AddDays(-3));
        WatchingRepurchasedOffer = new PriceAlertList(PurchaseSeed.RefundedBuyer);
        RepurchasedOfferBelowPrice = WatchingRepurchasedOffer.SetAlert(ProductSeed.ExistingOffer.Id, 20, 25, now);
        WithActiveAndTriggered = new PriceAlertList(ListBuyer);
        SmallestDifference = WithActiveAndTriggered.SetAlert(ProductSeed.ExistingOffer.Id, 20, 25, now);
        MiddleDifference = WithActiveAndTriggered.SetAlert(ProductSeed.CartOffer.Id, 10, 30, now);
        LargestDifference = WithActiveAndTriggered.SetAlert(ProductSeed.ExpensiveOffer.Id, 850, 900, now);
        Triggered = WithActiveAndTriggered.SetAlert(ProductSeed.DiscountOffer.Id, 39, 40, now);
        WithActiveAndTriggered.DeactivateForPriceDrop(ProductSeed.DiscountOffer.Id, 38);
        WithActiveAndTriggered.MarkNotified(Triggered.Id, now);
        All = [WatchingDiscountOffer, WatchingExpensiveOfferBeforeDiscount, WatchingRepurchasedOffer,
            WithActiveAndTriggered];
    }
}
