using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class TourResumingTests
{
    private static readonly Guid Tourist = Guid.NewGuid();
    private static readonly Guid Tour = Guid.NewGuid();
    private static readonly DateTime Now = DateTime.UtcNow;

    [Fact]
    public void Resumed_session_is_in_progress_again_with_its_reached_key_points_and_the_pause_recorded()
    {
        var keyPointId = Guid.NewGuid();
        var abandonedAt = Now.AddDays(-3);
        var execution = StartedAt(abandonedAt.AddHours(-1));
        execution.ReachKeyPoint(keyPointId, null, false, abandonedAt.AddMinutes(-10));
        execution.Abandon(abandonedAt);

        new TourResuming().Resume(execution, [execution], true, Now);

        execution.Status.Should().Be(TourExecutionStatus.InProgress);
        execution.AbandonedAt.Should().BeNull();
        execution.LastActivityAt.Should().Be(Now);
        execution.HasReached(keyPointId).Should().BeTrue();
        execution.Pauses.Should().Equal(new TourPause(abandonedAt, Now));
    }

    [Fact]
    public void Session_can_be_resumed_exactly_seven_days_after_its_last_activity()
    {
        var execution = AbandonedWithLastActivityAt(Now.AddDays(-7));

        new TourResuming().Resume(execution, [execution], true, Now);

        execution.Status.Should().Be(TourExecutionStatus.InProgress);
    }

    [Fact]
    public void Session_cannot_be_resumed_more_than_seven_days_after_its_last_activity()
    {
        var execution = AbandonedWithLastActivityAt(Now.AddDays(-7).AddSeconds(-1));

        var resume = () => new TourResuming().Resume(execution, [execution], true, Now);

        resume.Should().Throw<DomainException>();
        execution.Status.Should().Be(TourExecutionStatus.Abandoned);
    }

    [Fact]
    public void Only_the_last_session_of_a_tour_can_be_resumed()
    {
        var earlier = AbandonedWithLastActivityAt(Now.AddDays(-3));
        var later = AbandonedWithLastActivityAt(Now.AddDays(-2));

        var resume = () => new TourResuming().Resume(earlier, [earlier, later], true, Now);

        resume.Should().Throw<DomainException>();
    }

    [Fact]
    public void Later_session_of_another_tour_does_not_prevent_resuming()
    {
        var execution = AbandonedWithLastActivityAt(Now.AddDays(-3));
        var otherTour = new TourExecution(Guid.NewGuid(), Tourist, new Location(45.25, 19.85), Now.AddDays(-1));
        otherTour.Abandon(Now.AddDays(-1));

        new TourResuming().Resume(execution, [execution, otherTour], true, Now);

        execution.Status.Should().Be(TourExecutionStatus.InProgress);
    }

    [Fact]
    public void Session_cannot_be_resumed_while_another_tour_is_in_progress()
    {
        var execution = AbandonedWithLastActivityAt(Now.AddDays(-3));
        var inProgress = new TourExecution(Guid.NewGuid(), Tourist, new Location(45.25, 19.85), Now.AddHours(-1));

        var resume = () => new TourResuming().Resume(execution, [execution, inProgress], true, Now);

        resume.Should().Throw<DomainException>();
    }

    [Fact]
    public void Session_of_a_tour_the_tourist_no_longer_owns_cannot_be_resumed()
    {
        var execution = AbandonedWithLastActivityAt(Now.AddDays(-3));

        var resume = () => new TourResuming().Resume(execution, [execution], false, Now);

        resume.Should().Throw<DomainException>();
    }

    [Fact]
    public void Session_abandoned_because_no_place_is_left_in_its_plan_cannot_be_resumed()
    {
        var keyPointId = Guid.NewGuid();
        var plan = new ExecutionPlan(TransportMode.Walking, Now, [new ExecutionStop(keyPointId, null, PlannedStopOutcome.Kept, null, Now)]);
        var emptyPlan = new ExecutionPlan(TransportMode.Walking, Now,
            [new ExecutionStop(keyPointId, null, PlannedStopOutcome.Dropped, UnavailabilityReason.ReportedClosed, Now)]);
        var execution = new TourExecution(Tour, Tourist, new Location(45.25, 19.85), plan, [], Now);
        execution.ReportClosed(keyPointId, emptyPlan, Now);

        var resume = () => new TourResuming().Resume(execution, [execution], true, Now);

        resume.Should().Throw<DomainException>();
        execution.Status.Should().Be(TourExecutionStatus.Abandoned);
    }

    [Fact]
    public void Completed_session_cannot_be_resumed()
    {
        var execution = StartedAt(Now.AddDays(-3));
        execution.ReachKeyPoint(Guid.NewGuid(), null, true, Now.AddDays(-3));

        var resume = () => new TourResuming().Resume(execution, [execution], true, Now);

        resume.Should().Throw<DomainException>();
        execution.Status.Should().Be(TourExecutionStatus.Completed);
    }

    private static TourExecution StartedAt(DateTime startedAt)
    {
        return new TourExecution(Tour, Tourist, new Location(45.25, 19.85), startedAt);
    }

    private static TourExecution AbandonedWithLastActivityAt(DateTime lastActivityAt)
    {
        var execution = StartedAt(lastActivityAt);
        execution.Abandon(lastActivityAt);
        return execution;
    }
}
