using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class ChallengeAnalyticsTests
{
    private static readonly DateTime Start = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Analytics_of_a_tour_that_is_not_published_is_rejected()
    {
        var challenge = new KeyPointChallenge(ChallengeKind.Quiz, Guid.NewGuid());
        var draft = new Tour(Guid.NewGuid(), "Priprema", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        draft.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        draft.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        draft.AttachChallenge(draft.KeyPoints[0].Id, challenge, true);

        var analyze = () => new ChallengeAnalytics().Analyze(draft, []);

        analyze.Should().Throw<DomainException>();
    }

    [Fact]
    public void Funnel_holds_only_key_points_with_a_bound_challenge_in_tour_order()
    {
        var tour = CreateTour();

        var funnel = new ChallengeAnalytics().Analyze(tour, []);

        funnel.Steps.Select(step => step.KeyPointId).Should().Equal(
            tour.KeyPoints[0].Id, tour.KeyPoints[2].Id, tour.KeyPoints[3].Id, tour.KeyPoints[4].Id);
    }

    [Fact]
    public void Session_unlocked_without_solving_is_left_out_of_the_rate_and_a_session_with_the_challenge_solved_before_reaching_counts()
    {
        var tour = CreateTour();
        var keyPointId = tour.KeyPoints[0].Id;
        var solvedAtKeyPoint = Begin(tour);
        solvedAtKeyPoint.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));
        solvedAtKeyPoint.UnlockStory(keyPointId, StoryUnlockMethod.Solving, Start.AddMinutes(15));
        var solvedBeforeReaching = Begin(tour);
        solvedBeforeReaching.ReachKeyPoint(keyPointId, true, false, Start.AddMinutes(10));
        solvedBeforeReaching.UnlockStory(keyPointId, StoryUnlockMethod.Solving, Start.AddMinutes(11));
        var unlockedWithoutSolving = Begin(tour);
        unlockedWithoutSolving.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));
        unlockedWithoutSolving.UnlockStory(keyPointId, StoryUnlockMethod.ChallengeInactive, Start.AddMinutes(12));
        var stillLocked = Begin(tour);
        stillLocked.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));

        var funnel = new ChallengeAnalytics().Analyze(tour, [solvedAtKeyPoint, solvedBeforeReaching, unlockedWithoutSolving, stillLocked]);

        var step = funnel.Steps[0];
        step.ReachedCount.Should().Be(4);
        step.UnlockedCount.Should().Be(2);
        step.UnlockRate.Should().BeApproximately(2.0 / 3, 0.0001);
    }

    [Fact]
    public void Session_whose_plan_ends_at_a_key_point_is_left_out_of_the_funnel_of_its_challenge()
    {
        var tour = CreateTour();
        var now = new DateTimeOffset(Start);
        var stops = tour.KeyPoints.Take(1)
            .Select(keyPoint => new ExecutionStop(keyPoint.Id, null, PlannedStopOutcome.Kept, null, now.DateTime))
            .ToList();
        var endsAtKeyPoint = new TourExecution(tour.Id, Guid.NewGuid(), new Location(45.25, 19.85),
            new ExecutionPlan(TransportMode.Walking, now.DateTime, stops), [], now);
        endsAtKeyPoint.ReachKeyPoint(tour.KeyPoints[0].Id, false, false, Start.AddMinutes(10));

        var funnel = new ChallengeAnalytics().Analyze(tour, [endsAtKeyPoint]);

        funnel.Steps[0].ReachedCount.Should().Be(0);
        funnel.Steps[0].UnlockRate.Should().BeNull();
    }

    [Fact]
    public void Average_time_to_unlock_runs_from_reaching_to_unlocking_without_sessions_unlocked_without_solving_or_solved_before_reaching()
    {
        var tour = CreateTour();
        var keyPointId = tour.KeyPoints[0].Id;
        var inSixMinutes = Begin(tour);
        inSixMinutes.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));
        inSixMinutes.UnlockStory(keyPointId, StoryUnlockMethod.Solving, Start.AddMinutes(16));
        var inTenMinutes = Begin(tour);
        inTenMinutes.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));
        inTenMinutes.UnlockStory(keyPointId, StoryUnlockMethod.Solving, Start.AddMinutes(20));
        var solvedBeforeReaching = Begin(tour);
        solvedBeforeReaching.ReachKeyPoint(keyPointId, true, false, Start.AddMinutes(10));
        solvedBeforeReaching.UnlockStory(keyPointId, StoryUnlockMethod.Solving, Start.AddMinutes(70));
        var unlockedWithoutSolving = Begin(tour);
        unlockedWithoutSolving.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));
        unlockedWithoutSolving.UnlockStory(keyPointId, StoryUnlockMethod.ChallengeInactive, Start.AddMinutes(90));

        var funnel = new ChallengeAnalytics().Analyze(tour, [inSixMinutes, inTenMinutes, solvedBeforeReaching, unlockedWithoutSolving]);

        funnel.Steps[0].AverageMinutesToUnlock.Should().Be(8);
    }

    [Fact]
    public void Session_abandoned_while_the_story_was_locked_is_counted_at_that_key_point_and_one_abandoned_after_unlocking_is_not()
    {
        var tour = CreateTour();
        var keyPointId = tour.KeyPoints[0].Id;
        var abandonedWhileLocked = Begin(tour);
        abandonedWhileLocked.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));
        abandonedWhileLocked.Abandon(Start.AddMinutes(20));
        var abandonedAfterUnlocking = Begin(tour);
        abandonedAfterUnlocking.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));
        abandonedAfterUnlocking.UnlockStory(keyPointId, StoryUnlockMethod.Solving, Start.AddMinutes(15));
        abandonedAfterUnlocking.Abandon(Start.AddMinutes(20));
        var lockedInProgress = Begin(tour);
        lockedInProgress.ReachKeyPoint(keyPointId, false, false, Start.AddMinutes(10));

        var funnel = new ChallengeAnalytics().Analyze(tour, [abandonedWhileLocked, abandonedAfterUnlocking, lockedInProgress]);

        funnel.Steps[0].AbandonedWhileLockedCount.Should().Be(1);
    }

    [Fact]
    public void Every_key_point_with_the_lowest_rate_is_the_hardest_and_one_nobody_reached_has_no_rate_and_is_not_the_hardest()
    {
        var tour = CreateTour();
        var solvingAll = Begin(tour);
        solvingAll.ReachKeyPoint(tour.KeyPoints[0].Id, false, false, Start.AddMinutes(10));
        solvingAll.UnlockStory(tour.KeyPoints[0].Id, StoryUnlockMethod.Solving, Start.AddMinutes(15));
        solvingAll.ReachKeyPoint(tour.KeyPoints[1].Id, null, false, Start.AddMinutes(20));
        solvingAll.ReachKeyPoint(tour.KeyPoints[2].Id, false, false, Start.AddMinutes(30));
        solvingAll.UnlockStory(tour.KeyPoints[2].Id, StoryUnlockMethod.Solving, Start.AddMinutes(35));
        solvingAll.ReachKeyPoint(tour.KeyPoints[3].Id, false, false, Start.AddMinutes(40));
        solvingAll.UnlockStory(tour.KeyPoints[3].Id, StoryUnlockMethod.Solving, Start.AddMinutes(45));
        var solvingNone = Begin(tour);
        solvingNone.ReachKeyPoint(tour.KeyPoints[0].Id, false, false, Start.AddMinutes(10));
        solvingNone.ReachKeyPoint(tour.KeyPoints[1].Id, null, false, Start.AddMinutes(20));
        solvingNone.ReachKeyPoint(tour.KeyPoints[2].Id, false, false, Start.AddMinutes(30));

        var funnel = new ChallengeAnalytics().Analyze(tour, [solvingAll, solvingNone]);

        funnel.Steps.Select(step => step.IsHardest).Should().Equal(true, true, false, false);
        funnel.Steps[3].UnlockRate.Should().BeNull();
    }

    private static TourExecution Begin(Tour tour) =>
        new(tour.Id, Guid.NewGuid(), new Location(45.24, 19.84), Start);

    // Six key points: the first, third, fourth and fifth with a challenge, the second and the last without.
    private static Tour CreateTour()
    {
        var first = new KeyPointChallenge(ChallengeKind.Quiz, Guid.NewGuid());
        var third = new KeyPointChallenge(ChallengeKind.LocationChallenge, Guid.NewGuid());
        var fourth = new KeyPointChallenge(ChallengeKind.Quiz, Guid.NewGuid());
        var fifth = new KeyPointChallenge(ChallengeKind.LocationChallenge, Guid.NewGuid());
        var tour = new Tour(Guid.NewGuid(), "Šetnja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        tour.AddKeyPoint(new KeyPoint("Treća", "Treća tačka.", "/images/treca.jpg", null, new Location(45.27, 19.87), true), 2);
        tour.AddKeyPoint(new KeyPoint("Četvrta", "Četvrta tačka.", "/images/cetvrta.jpg", null, new Location(45.28, 19.88), true), 3);
        tour.AddKeyPoint(new KeyPoint("Peta", "Peta tačka.", "/images/peta.jpg", null, new Location(45.29, 19.89), true), 4);
        tour.AddKeyPoint(new KeyPoint("Šesta", "Šesta tačka.", "/images/sesta.jpg", null, new Location(45.30, 19.90), true), 5);
        tour.AttachChallenge(tour.KeyPoints[0].Id, first, true);
        tour.AttachChallenge(tour.KeyPoints[2].Id, third, true);
        tour.AttachChallenge(tour.KeyPoints[3].Id, fourth, true);
        tour.AttachChallenge(tour.KeyPoints[4].Id, fifth, true);
        tour.Publish(new TourPricing(TourPricingType.Free, null), [first, third, fourth, fifth]);
        return tour;
    }
}
