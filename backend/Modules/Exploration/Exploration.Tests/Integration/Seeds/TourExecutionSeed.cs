using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourExecutionSeed
{
    public static readonly TourExecution ExplorersVineyardsByBicycleWithFirstKeyPointReached;
    public static readonly TourExecution SecondExplorersMonasteriesCompleted;
    public static readonly TourExecution ExplorersSuboticaCompletedWithFirstDetailFound;
    public static readonly TourExecution ExplorersSuboticaAbandonedAfterFirstKeyPoint;

    static TourExecutionSeed()
    {
        ExplorersVineyardsByBicycleWithFirstKeyPointReached = new(TourSeed.PublishedVineyardsByBicycleEasy.Id, WellKnownUsers.Explorer, new Location(45.2, 19.93), DateTime.UtcNow.AddMinutes(-30));
        ExplorersVineyardsByBicycleWithFirstKeyPointReached.ReachKeyPoint(TourSeed.PublishedVineyardsByBicycleEasy.KeyPoints[0].Id, false, DateTime.UtcNow.AddMinutes(-20));

        SecondExplorersMonasteriesCompleted = new(TourSeed.PublishedMonasteries.Id, WellKnownUsers.SecondExplorer, new Location(45.121, 19.944), DateTime.UtcNow.AddDays(-2));
        SecondExplorersMonasteriesCompleted.ReachKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[0].Id, false, DateTime.UtcNow.AddDays(-2).AddHours(1));
        SecondExplorersMonasteriesCompleted.ReachKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[1].Id, true, DateTime.UtcNow.AddDays(-2).AddHours(3));

        ExplorersSuboticaCompletedWithFirstDetailFound = new(TourSeed.PublishedSuboticaWithDetails.Id, WellKnownUsers.Explorer, new Location(46.1, 19.665), DateTime.UtcNow.AddDays(-3));
        ExplorersSuboticaCompletedWithFirstDetailFound.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, false, DateTime.UtcNow.AddDays(-3).AddMinutes(10));
        ExplorersSuboticaCompletedWithFirstDetailFound.FindDetail(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Details[0].Id, DateTime.UtcNow.AddDays(-3).AddMinutes(15));
        ExplorersSuboticaCompletedWithFirstDetailFound.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[1].Id, true, DateTime.UtcNow.AddDays(-3).AddMinutes(30));

        ExplorersSuboticaAbandonedAfterFirstKeyPoint = new(TourSeed.PublishedSuboticaWithDetails.Id, WellKnownUsers.Explorer, new Location(46.1, 19.665), DateTime.UtcNow.AddDays(-5));
        ExplorersSuboticaAbandonedAfterFirstKeyPoint.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, false, DateTime.UtcNow.AddDays(-5).AddMinutes(10));
        ExplorersSuboticaAbandonedAfterFirstKeyPoint.Abandon(DateTime.UtcNow.AddDays(-5).AddMinutes(20));
    }

    public static TourExecution[] All => [ExplorersVineyardsByBicycleWithFirstKeyPointReached, SecondExplorersMonasteriesCompleted, ExplorersSuboticaCompletedWithFirstDetailFound, ExplorersSuboticaAbandonedAfterFirstKeyPoint];
}
