using Payment.Domain.Discounts;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class DiscountSeed
{
    public static readonly Discount ExplorerFinished;
    public static readonly Discount ExplorerFinishedWithSales;
    public static readonly Discount ExplorerEndedEarly;
    public static readonly Discount ExplorerActive;
    public static readonly Discount ExplorerScheduled;
    public static readonly Discount ExplorerScheduledLater;
    public static readonly Discount SecondExplorerScheduled;
    public static readonly Discount SecondExplorerFinished;
    public static readonly Discount[] All;

    static DiscountSeed()
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var planning = new DiscountPlanning();
        ExplorerFinished = planning.Plan(WellKnownUsers.Explorer, [ProductSeed.ExpensiveOffer], [],
            [ProductSeed.ExpensiveOffer.Id], 15, new DiscountPeriod(today.AddDays(-20), today.AddDays(-15)),
            now.AddDays(-20));
        ExplorerFinishedWithSales = planning.Plan(WellKnownUsers.Explorer,
            [ProductSeed.ReviewedOffer, ProductSeed.ReviewedOfferWithShortHistory], [],
            [ProductSeed.ReviewedOffer.Id, ProductSeed.ReviewedOfferWithShortHistory.Id], 20,
            new DiscountPeriod(today.AddDays(-20), today.AddDays(-15)), now.AddDays(-20));
        ExplorerEndedEarly = planning.Plan(WellKnownUsers.Explorer, [ProductSeed.DiscountOffer], [],
            [ProductSeed.DiscountOffer.Id], 25, new DiscountPeriod(today.AddDays(-6), today.AddDays(3)),
            now.AddDays(-6));
        ExplorerEndedEarly.EndEarly(WellKnownUsers.Explorer, now.AddDays(-4));
        ExplorerActive = planning.Plan(WellKnownUsers.Explorer, [ProductSeed.ExpensiveOffer], [],
            [ProductSeed.ExpensiveOffer.Id], 10, new DiscountPeriod(today.AddDays(-2), today.AddDays(5)),
            now.AddDays(-2));
        ExplorerScheduled = planning.Plan(WellKnownUsers.Explorer,
            [ProductSeed.ExpensiveOffer, ProductSeed.DiscountOffer], [],
            [ProductSeed.ExpensiveOffer.Id, ProductSeed.DiscountOffer.Id], 20,
            new DiscountPeriod(today.AddDays(10), today.AddDays(15)), now);
        ExplorerScheduledLater = planning.Plan(WellKnownUsers.Explorer, [ProductSeed.DiscountOffer], [],
            [ProductSeed.DiscountOffer.Id], 35, new DiscountPeriod(today.AddDays(60), today.AddDays(65)), now);
        SecondExplorerScheduled = planning.Plan(WellKnownUsers.SecondExplorer, [ProductSeed.ExistingOffer], [],
            [ProductSeed.ExistingOffer.Id], 50, new DiscountPeriod(today.AddDays(10), today.AddDays(15)), now);
        SecondExplorerFinished = planning.Plan(WellKnownUsers.SecondExplorer, [ProductSeed.CartOffer], [],
            [ProductSeed.CartOffer.Id], 20, new DiscountPeriod(today.AddDays(-10), today.AddDays(-1)),
            now.AddDays(-10));
        All = [ExplorerFinished, ExplorerFinishedWithSales, ExplorerEndedEarly, ExplorerActive, ExplorerScheduled,
            ExplorerScheduledLater, SecondExplorerScheduled, SecondExplorerFinished];
    }
}
