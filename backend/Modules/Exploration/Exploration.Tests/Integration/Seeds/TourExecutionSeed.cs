using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourExecutionSeed
{
    public static readonly TourExecution ExplorersVineyardsByBicycleWithFirstKeyPointReached;
    public static readonly TourExecution SecondExplorersMonasteriesCompleted;
    public static readonly TourExecution ExplorersEarlierVineyardsByBicycleAbandonedAfterListening;
    public static readonly TourExecution ExplorersSuboticaCompletedWithFirstDetailFound;
    public static readonly TourExecution ExplorersSuboticaAbandonedAfterFirstKeyPoint;

    static TourExecutionSeed()
    {
        ExplorersVineyardsByBicycleWithFirstKeyPointReached = new(TourSeed.PublishedVineyardsByBicycleEasy.Id, WellKnownUsers.Explorer, new Location(45.2, 19.93), DateTime.UtcNow.AddMinutes(-30));
        ExplorersVineyardsByBicycleWithFirstKeyPointReached.ReachKeyPoint(TourSeed.PublishedVineyardsByBicycleEasy.KeyPoints[0].Id, false, DateTime.UtcNow.AddMinutes(-20));

        SecondExplorersMonasteriesCompleted = new(TourSeed.PublishedMonasteries.Id, WellKnownUsers.SecondExplorer, new Location(45.121, 19.944), DateTime.UtcNow.AddDays(-2));
        SecondExplorersMonasteriesCompleted.ReachKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[0].Id, false, DateTime.UtcNow.AddDays(-2).AddHours(1));
        SecondExplorersMonasteriesCompleted.ReachKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[1].Id, true, DateTime.UtcNow.AddDays(-2).AddHours(3));

        // The first story was stopped at 20 s, then replayed to 50 s of its 80 s; the second was heard to the end.
        var listening = new NarrationListening();
        var vineyards = TourSeed.PublishedVineyardsByBicycleEasy;
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening = new(vineyards.Id, WellKnownUsers.Explorer, new Location(45.2, 19.93), DateTime.UtcNow.AddDays(-5));
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening.ReachKeyPoint(vineyards.KeyPoints[0].Id, false, DateTime.UtcNow.AddDays(-5).AddMinutes(10));
        listening.Record(ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, TourSeed.VineyardsStartStoryWithActiveTake, vineyards.KeyPoints[0].Id, 20, DateTime.UtcNow.AddDays(-5).AddMinutes(11));
        listening.Record(ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, TourSeed.VineyardsStartStoryWithActiveTake, vineyards.KeyPoints[0].Id, 50, DateTime.UtcNow.AddDays(-5).AddMinutes(13));
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening.ReachKeyPoint(vineyards.KeyPoints[1].Id, false, DateTime.UtcNow.AddDays(-5).AddMinutes(30));
        listening.Record(ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, TourSeed.VineyardsCellarStoryWithActiveGeneratedTake, vineyards.KeyPoints[1].Id, 45, DateTime.UtcNow.AddDays(-5).AddMinutes(31));
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening.Abandon(DateTime.UtcNow.AddDays(-5).AddHours(1));

        ExplorersSuboticaCompletedWithFirstDetailFound = new(TourSeed.PublishedSuboticaWithDetails.Id, WellKnownUsers.Explorer, new Location(46.1, 19.665), DateTime.UtcNow.AddDays(-3));
        ExplorersSuboticaCompletedWithFirstDetailFound.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, false, DateTime.UtcNow.AddDays(-3).AddMinutes(10));
        ExplorersSuboticaCompletedWithFirstDetailFound.FindDetail(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Details[0].Id, DateTime.UtcNow.AddDays(-3).AddMinutes(15));
        ExplorersSuboticaCompletedWithFirstDetailFound.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[1].Id, true, DateTime.UtcNow.AddDays(-3).AddMinutes(30));

        ExplorersSuboticaAbandonedAfterFirstKeyPoint = new(TourSeed.PublishedSuboticaWithDetails.Id, WellKnownUsers.Explorer, new Location(46.1, 19.665), DateTime.UtcNow.AddDays(-5));
        ExplorersSuboticaAbandonedAfterFirstKeyPoint.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, false, DateTime.UtcNow.AddDays(-5).AddMinutes(10));
        ExplorersSuboticaAbandonedAfterFirstKeyPoint.Abandon(DateTime.UtcNow.AddDays(-5).AddMinutes(20));
    }

    public static TourExecution[] All => [ExplorersVineyardsByBicycleWithFirstKeyPointReached, SecondExplorersMonasteriesCompleted, ExplorersSuboticaCompletedWithFirstDetailFound, ExplorersSuboticaAbandonedAfterFirstKeyPoint, ExplorersEarlierVineyardsByBicycleAbandonedAfterListening];
}
