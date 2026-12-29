using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourExecutionSeed
{
    // Tourists known only to this module, because a tourist has at most one session in progress and
    // the well-known explorers' sessions are used by other tests. Only the last one has solved a challenge
    // in Games, in KeyPointChallengeAttemptSeed.
    public static readonly Guid TouristAtRetiredQuiz = Guid.Parse("20000000-0000-0000-0000-000000000021");
    public static readonly Guid TouristAtUnsolvedLocationChallenge = Guid.Parse("20000000-0000-0000-0000-000000000022");
    public static readonly Guid TouristApproachingUnsolvedLocationChallenge = Guid.Parse("20000000-0000-0000-0000-000000000023");
    public static readonly Guid TouristWhoSolvedLocationChallengeBeforeTour = Guid.Parse("20000000-0000-0000-0000-000000000024");

    public static readonly TourExecution ExplorersVineyardsByBicycleWithFirstKeyPointReached;
    public static readonly TourExecution SecondExplorersMonasteriesCompleted;
    public static readonly TourExecution ExplorersEarlierVineyardsByBicycleAbandonedAfterListening;
    public static readonly TourExecution ExplorersSuboticaCompletedWithFirstDetailFound;
    public static readonly TourExecution ExplorersSuboticaAbandonedAfterFirstKeyPoint;
    public static readonly TourExecution OldTownInProgressWithRetiredQuizKeyPointReached;
    public static readonly TourExecution FutoskiParkInProgressWithUnsolvedChallengeKeyPointReached;
    public static readonly TourExecution FutoskiParkInProgressWithNothingReached;
    public static readonly TourExecution ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked;
    public static readonly TourExecution FutoskiParkInProgressWithChallengeSolvedBeforeTourKeyPointReached;
    public static readonly TourExecution SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint;

    static TourExecutionSeed()
    {
        ExplorersVineyardsByBicycleWithFirstKeyPointReached = new(TourSeed.PublishedVineyardsByBicycleEasy.Id, WellKnownUsers.Explorer, new Location(45.2, 19.93), DateTime.UtcNow.AddMinutes(-30));
        ExplorersVineyardsByBicycleWithFirstKeyPointReached.ReachKeyPoint(TourSeed.PublishedVineyardsByBicycleEasy.KeyPoints[0].Id, null, false, DateTime.UtcNow.AddMinutes(-20));

        SecondExplorersMonasteriesCompleted = new(TourSeed.PublishedMonasteries.Id, WellKnownUsers.SecondExplorer, new Location(45.121, 19.944), DateTime.UtcNow.AddDays(-2));
        SecondExplorersMonasteriesCompleted.ReachKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[0].Id, null, false, DateTime.UtcNow.AddDays(-2).AddHours(1));
        SecondExplorersMonasteriesCompleted.ReachKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[1].Id, null, true, DateTime.UtcNow.AddDays(-2).AddHours(3));

        // The first story was stopped at 20 s, then replayed to 50 s of the 60 s its trimmed take plays; the second was heard to the end.
        var listening = new NarrationListening();
        var vineyards = TourSeed.PublishedVineyardsByBicycleEasy;
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening = new(vineyards.Id, WellKnownUsers.Explorer, new Location(45.2, 19.93), DateTime.UtcNow.AddDays(-5));
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening.ReachKeyPoint(vineyards.KeyPoints[0].Id, null, false, DateTime.UtcNow.AddDays(-5).AddMinutes(10));
        listening.Record(ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, TourSeed.VineyardsStartStoryWithActiveTrimmedTake, vineyards.KeyPoints[0].Id, 20, DateTime.UtcNow.AddDays(-5).AddMinutes(11));
        listening.Record(ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, TourSeed.VineyardsStartStoryWithActiveTrimmedTake, vineyards.KeyPoints[0].Id, 50, DateTime.UtcNow.AddDays(-5).AddMinutes(13));
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening.ReachKeyPoint(vineyards.KeyPoints[1].Id, null, false, DateTime.UtcNow.AddDays(-5).AddMinutes(30));
        listening.Record(ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, TourSeed.VineyardsCellarStoryWithActiveGeneratedTake, vineyards.KeyPoints[1].Id, 45, DateTime.UtcNow.AddDays(-5).AddMinutes(31));
        ExplorersEarlierVineyardsByBicycleAbandonedAfterListening.Abandon(DateTime.UtcNow.AddDays(-5).AddHours(1));

        ExplorersSuboticaCompletedWithFirstDetailFound = new(TourSeed.PublishedSuboticaWithDetails.Id, WellKnownUsers.Explorer, new Location(46.1, 19.665), DateTime.UtcNow.AddDays(-3));
        ExplorersSuboticaCompletedWithFirstDetailFound.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, null, false, DateTime.UtcNow.AddDays(-3).AddMinutes(10));
        ExplorersSuboticaCompletedWithFirstDetailFound.FindDetail(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Details[0].Id, DateTime.UtcNow.AddDays(-3).AddMinutes(15));
        ExplorersSuboticaCompletedWithFirstDetailFound.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[1].Id, null, true, DateTime.UtcNow.AddDays(-3).AddMinutes(30));

        ExplorersSuboticaAbandonedAfterFirstKeyPoint = new(TourSeed.PublishedSuboticaWithDetails.Id, WellKnownUsers.Explorer, new Location(46.1, 19.665), DateTime.UtcNow.AddDays(-5));
        ExplorersSuboticaAbandonedAfterFirstKeyPoint.ReachKeyPoint(TourSeed.PublishedSuboticaWithDetails.KeyPoints[0].Id, null, false, DateTime.UtcNow.AddDays(-5).AddMinutes(10));
        ExplorersSuboticaAbandonedAfterFirstKeyPoint.Abandon(DateTime.UtcNow.AddDays(-5).AddMinutes(20));

        OldTownInProgressWithRetiredQuizKeyPointReached = new(TourSeed.PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.Id, TouristAtRetiredQuiz, new Location(45.255, 19.845), DateTime.UtcNow.AddMinutes(-30));
        OldTownInProgressWithRetiredQuizKeyPointReached.ReachKeyPoint(TourSeed.PublishedOldTownWithFirstKeyPointBoundToRetiredQuiz.KeyPoints[0].Id, false, false, DateTime.UtcNow.AddMinutes(-20));

        FutoskiParkInProgressWithUnsolvedChallengeKeyPointReached = new(TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.Id, TouristAtUnsolvedLocationChallenge, new Location(45.25, 19.85), DateTime.UtcNow.AddMinutes(-30));
        FutoskiParkInProgressWithUnsolvedChallengeKeyPointReached.ReachKeyPoint(TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.KeyPoints[0].Id, false, false, DateTime.UtcNow.AddMinutes(-20));

        FutoskiParkInProgressWithNothingReached = new(TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.Id, TouristApproachingUnsolvedLocationChallenge, new Location(45.25, 19.85), DateTime.UtcNow.AddMinutes(-10));

        // The first story was unlocked without solving, because its quiz is retired; the second stays locked.
        ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked = new(TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.Id, WellKnownUsers.Explorer, new Location(45.255, 19.845), DateTime.UtcNow.AddDays(-4));
        ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked.ReachKeyPoint(TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.KeyPoints[0].Id, false, false, DateTime.UtcNow.AddDays(-4).AddMinutes(10));
        ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked.UnlockStory(TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.KeyPoints[0].Id, StoryUnlockMethod.ChallengeInactive, DateTime.UtcNow.AddDays(-4).AddMinutes(15));
        ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked.ReachKeyPoint(TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.KeyPoints[1].Id, false, false, DateTime.UtcNow.AddDays(-4).AddMinutes(30));
        ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked.Abandon(DateTime.UtcNow.AddDays(-4).AddMinutes(40));

        FutoskiParkInProgressWithChallengeSolvedBeforeTourKeyPointReached = new(TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.Id, TouristWhoSolvedLocationChallengeBeforeTour, new Location(45.25, 19.85), DateTime.UtcNow.AddMinutes(-30));
        FutoskiParkInProgressWithChallengeSolvedBeforeTourKeyPointReached.ReachKeyPoint(TourSeed.PublishedFutoskiParkWithFirstKeyPointBoundToActiveLocationChallenge.KeyPoints[0].Id, true, false, DateTime.UtcNow.AddMinutes(-20));

        // The tourist's only session of a tour they own, abandoned recently enough to be resumed.
        SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint = new(TourSeed.ArchivedOldTownWalk.Id, WellKnownUsers.SecondExplorer, new Location(45.255, 19.845), DateTime.UtcNow.AddDays(-1));
        SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint.RecordPosition(new Location(45.255, 19.845), DateTime.UtcNow.AddDays(-1).AddMinutes(5));
        SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint.RecordPosition(new Location(45.265, 19.845), DateTime.UtcNow.AddDays(-1).AddMinutes(10));
        SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint.ReachKeyPoint(TourSeed.ArchivedOldTownWalk.KeyPoints[0].Id, null, false, DateTime.UtcNow.AddDays(-1).AddMinutes(10));
        SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint.Abandon(DateTime.UtcNow.AddDays(-1).AddMinutes(20));
    }

    public static TourExecution[] All => [ExplorersVineyardsByBicycleWithFirstKeyPointReached, SecondExplorersMonasteriesCompleted, ExplorersSuboticaCompletedWithFirstDetailFound, ExplorersSuboticaAbandonedAfterFirstKeyPoint, OldTownInProgressWithRetiredQuizKeyPointReached, FutoskiParkInProgressWithUnsolvedChallengeKeyPointReached, FutoskiParkInProgressWithNothingReached, ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked, FutoskiParkInProgressWithChallengeSolvedBeforeTourKeyPointReached, ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint];
}
