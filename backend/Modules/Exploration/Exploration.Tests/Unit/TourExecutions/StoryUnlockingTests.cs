using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class StoryUnlockingTests
{
    [Fact]
    public void Solved_challenge_unlocks_the_story_by_solving_and_records_the_time()
    {
        var tour = CreateTourWithChallenge();
        var execution = StartExecutionWithFirstKeyPointReached(tour);
        var keyPointId = tour.KeyPoints[0].Id;
        var now = DateTime.UtcNow;

        new StoryUnlocking().Unlock(tour, execution, keyPointId, true, true, now);

        execution.UnlockedKeyPoints.Should().ContainSingle()
            .Which.Should().Be(new UnlockedKeyPoint(keyPointId, now, StoryUnlockMethod.Solving));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Challenge_that_is_no_longer_active_unlocks_the_story_without_solving(bool isCompleted)
    {
        var tour = CreateTourWithChallenge();
        var execution = StartExecutionWithFirstKeyPointReached(tour);
        var keyPointId = tour.KeyPoints[0].Id;
        var now = DateTime.UtcNow;

        new StoryUnlocking().Unlock(tour, execution, keyPointId, false, isCompleted, now);

        execution.UnlockedKeyPoints.Should().ContainSingle()
            .Which.Should().Be(new UnlockedKeyPoint(keyPointId, now, StoryUnlockMethod.ChallengeInactive));
    }

    [Fact]
    public void Active_challenge_that_is_not_solved_does_not_unlock_the_story()
    {
        var tour = CreateTourWithChallenge();
        var execution = StartExecutionWithFirstKeyPointReached(tour);

        var unlock = () => new StoryUnlocking().Unlock(tour, execution, tour.KeyPoints[0].Id, true, false, DateTime.UtcNow);

        unlock.Should().Throw<DomainException>();
        execution.HasUnlocked(tour.KeyPoints[0].Id).Should().BeFalse();
    }

    [Fact]
    public void Story_of_the_last_stop_of_the_plan_needs_no_solved_challenge()
    {
        var tour = CreateTourWithChallenge();
        var now = DateTimeOffset.UtcNow;
        var plan = new PathPlanning().PlanFor(tour, new Departure(now.DateTime, TransportMode.Walking, now.DateTime), []);
        var execution = new TourExecution(tour.Id, Guid.NewGuid(), new Location(45.24, 19.84), ExecutionPlan.Of(plan), [], now);
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, false, false, now.UtcDateTime);
        var neededBefore = new StoryUnlocking().NeedsUnlocking(execution, tour.KeyPoints[0].Id, true);
        execution.ReportClosed(tour.KeyPoints[1].Id, new PathPlanning().PlanRest(tour, execution, [tour.KeyPoints[1].Id], now), now);

        var needed = new StoryUnlocking().NeedsUnlocking(execution, tour.KeyPoints[0].Id, true);

        neededBefore.Should().BeTrue();
        needed.Should().BeFalse();
    }

    private static TourExecution StartExecutionWithFirstKeyPointReached(Tour tour)
    {
        var execution = new TourExecution(tour.Id, Guid.NewGuid(), new Location(45.24, 19.84), DateTime.UtcNow.AddHours(-1));
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, false, false, DateTime.UtcNow.AddMinutes(-10));
        return execution;
    }

    private static Tour CreateTourWithChallenge()
    {
        var challenge = new KeyPointChallenge(ChallengeKind.Quiz, Guid.NewGuid());
        var tour = new Tour(Guid.NewGuid(), "Šetnja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", "Prva tajna.", new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        tour.AttachChallenge(tour.KeyPoints[0].Id, challenge, true);
        tour.Publish(new TourPricing(TourPricingType.Free, null), [challenge]);
        return tour;
    }
}
