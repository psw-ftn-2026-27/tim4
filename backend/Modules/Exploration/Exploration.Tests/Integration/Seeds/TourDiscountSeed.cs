using Payment.Domain.Discounts;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

// Payment discounts of the seeded tours, all active and all on tours of the second explorer, so that
// Exploration learns through Payment's contract which tours are discounted.
internal static class TourDiscountSeed
{
    public static readonly Discount LakesHalfPrice;
    public static readonly Discount VineyardsByBicycleTenPercentOff;
    public static readonly Discount FortressWithHiddenFirstKeyPointFivePercentOff;

    static TourDiscountSeed()
    {
        var plannedAt = DateTime.UtcNow.AddDays(-2);
        var firstDay = DateOnly.FromDateTime(plannedAt);
        var lastDay = firstDay.AddDays(7);
        var planning = new DiscountPlanning();
        LakesHalfPrice = planning.Plan(WellKnownUsers.SecondExplorer, [TourProductSeed.LakesFor70], [],
            [TourProductSeed.LakesFor70.Id], 50,
            new DiscountPeriod(firstDay, lastDay), plannedAt);
        VineyardsByBicycleTenPercentOff = planning.Plan(WellKnownUsers.SecondExplorer,
            [TourProductSeed.VineyardsByBicycleFor60], [], [TourProductSeed.VineyardsByBicycleFor60.Id], 10,
            new DiscountPeriod(firstDay, lastDay), plannedAt);
        FortressWithHiddenFirstKeyPointFivePercentOff = planning.Plan(WellKnownUsers.SecondExplorer,
            [TourProductSeed.FortressWithHiddenFirstKeyPointFor40], [],
            [TourProductSeed.FortressWithHiddenFirstKeyPointFor40.Id], 5,
            new DiscountPeriod(firstDay, lastDay), plannedAt);
    }

    public static Discount[] All => [LakesHalfPrice, VineyardsByBicycleTenPercentOff, FortressWithHiddenFirstKeyPointFivePercentOff];
}
