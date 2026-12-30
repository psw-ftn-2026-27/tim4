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

    // Tourists with a plan for the tour through Karlovci, and one whose session reported a monastery today.
    public static readonly Guid TouristAtFirstKeyPointOfPlan = Guid.Parse("20000000-0000-0000-0000-000000000031");
    public static readonly Guid TouristPlanningKarlovci = Guid.Parse("20000000-0000-0000-0000-000000000032");
    public static readonly Guid TouristWhoReportedSecondKeyPoint = Guid.Parse("20000000-0000-0000-0000-000000000033");
    public static readonly Guid TouristBeforeReportedKeyPoint = Guid.Parse("20000000-0000-0000-0000-000000000034");
    public static readonly Guid TouristWhoReachedAlternative = Guid.Parse("20000000-0000-0000-0000-000000000035");
    public static readonly Guid TouristWithoutLastKeyPoint = Guid.Parse("20000000-0000-0000-0000-000000000036");
    public static readonly Guid TouristWhoReportedMonastery = Guid.Parse("20000000-0000-0000-0000-000000000037");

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
    public static readonly TourExecution KarlovciPlannedWithNothingReached;
    public static readonly TourExecution KarlovciOfAnotherTouristWithNothingReached;
    public static readonly TourExecution KarlovciWithSecondKeyPointReported;
    public static readonly TourExecution KarlovciWithFirstKeyPointReached;
    public static readonly TourExecution KarlovciWithAlternativeReached;
    public static readonly TourExecution KarlovciCompletedWithoutLastKeyPoint;
    public static readonly TourExecution MonasteriesWithFirstKeyPointReported;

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

        // The second key point is reported once today, by the tourist who then goes to its alternative.
        var planning = new PathPlanning();
        var now = DateTimeOffset.UtcNow;
        var karlovci = TourSeed.PublishedKarlovciWithAlternative;
        var wholePlan = planning.PlanFor(karlovci, new Departure(now.DateTime, TransportMode.Walking, now.DateTime), []);
        KarlovciPlannedWithNothingReached = new(karlovci.Id, TouristAtFirstKeyPointOfPlan, new Location(45.2025, 19.9335), ExecutionPlan.Of(wholePlan), [], now);
        KarlovciOfAnotherTouristWithNothingReached = new(karlovci.Id, TouristPlanningKarlovci, new Location(45.2025, 19.9335), ExecutionPlan.Of(wholePlan), [], now);

        KarlovciWithSecondKeyPointReported = new(karlovci.Id, TouristWhoReportedSecondKeyPoint, new Location(45.2025, 19.9335), ExecutionPlan.Of(wholePlan), [], now);
        KarlovciWithSecondKeyPointReported.ReachKeyPoint(karlovci.KeyPoints[0].Id, null, false, now.UtcDateTime);
        KarlovciWithSecondKeyPointReported.ReportClosed(karlovci.KeyPoints[1].Id, planning.PlanRest(karlovci, KarlovciWithSecondKeyPointReported, [karlovci.KeyPoints[1].Id], now), now);

        KarlovciWithFirstKeyPointReached = new(karlovci.Id, TouristBeforeReportedKeyPoint, new Location(45.2025, 19.9335), ExecutionPlan.Of(wholePlan), [], now);
        KarlovciWithFirstKeyPointReached.ReachKeyPoint(karlovci.KeyPoints[0].Id, null, false, now.UtcDateTime);

        var planWithAlternative = planning.PlanFor(karlovci, new Departure(now.DateTime, TransportMode.Walking, now.DateTime), [karlovci.KeyPoints[1].Id]);
        KarlovciWithAlternativeReached = new(karlovci.Id, TouristWhoReachedAlternative, new Location(45.2025, 19.9335), ExecutionPlan.Of(planWithAlternative), [karlovci.KeyPoints[1].Id], now);
        KarlovciWithAlternativeReached.ReachKeyPoint(karlovci.KeyPoints[0].Id, null, false, now.UtcDateTime);
        KarlovciWithAlternativeReached.ReachKeyPoint(karlovci.KeyPoints[1].Id, null, false, now.UtcDateTime);

        // The last key point was closed by its author when the plan was made, and is open again.
        KarlovciCompletedWithoutLastKeyPoint = new(karlovci.Id, TouristWithoutLastKeyPoint, new Location(45.2025, 19.9335), new ExecutionPlan(TransportMode.Walking, now.DateTime,
            [new(karlovci.KeyPoints[0].Id, null, PlannedStopOutcome.Kept, null, now.DateTime), new(karlovci.KeyPoints[1].Id, null, PlannedStopOutcome.Kept, null, now.DateTime), new(karlovci.KeyPoints[2].Id, null, PlannedStopOutcome.Dropped, UnavailabilityReason.TemporarilyClosed, now.DateTime)]), [], now);
        KarlovciCompletedWithoutLastKeyPoint.ReachKeyPoint(karlovci.KeyPoints[0].Id, null, false, now.UtcDateTime);
        KarlovciCompletedWithoutLastKeyPoint.ReachKeyPoint(karlovci.KeyPoints[1].Id, null, false, now.UtcDateTime);

        var monasteries = TourSeed.PublishedMonasteries;
        MonasteriesWithFirstKeyPointReported = new(monasteries.Id, TouristWhoReportedMonastery, new Location(45.12, 19.94),
            ExecutionPlan.Of(planning.PlanFor(monasteries, new Departure(now.DateTime, TransportMode.Car, now.DateTime), [])), [], now);
        MonasteriesWithFirstKeyPointReported.ReportClosed(monasteries.KeyPoints[0].Id, planning.PlanRest(monasteries, MonasteriesWithFirstKeyPointReported, [monasteries.KeyPoints[0].Id], now), now);
    }

    public static TourExecution[] All => [ExplorersVineyardsByBicycleWithFirstKeyPointReached, SecondExplorersMonasteriesCompleted, ExplorersSuboticaCompletedWithFirstDetailFound, ExplorersSuboticaAbandonedAfterFirstKeyPoint, OldTownInProgressWithRetiredQuizKeyPointReached, FutoskiParkInProgressWithUnsolvedChallengeKeyPointReached, FutoskiParkInProgressWithNothingReached, ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked, FutoskiParkInProgressWithChallengeSolvedBeforeTourKeyPointReached, ExplorersEarlierVineyardsByBicycleAbandonedAfterListening, SecondExplorersOldTownWalkAbandonedAfterFirstKeyPoint, KarlovciPlannedWithNothingReached, KarlovciOfAnotherTouristWithNothingReached, KarlovciWithSecondKeyPointReported, KarlovciWithFirstKeyPointReached, KarlovciWithAlternativeReached, KarlovciCompletedWithoutLastKeyPoint, MonasteriesWithFirstKeyPointReported];
}
