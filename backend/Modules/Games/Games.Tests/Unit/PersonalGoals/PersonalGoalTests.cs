using FluentAssertions;
using Games.Domain.Experience;
using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public sealed class PersonalGoalTests
{
    private static readonly DateTime CreatedAt = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Deadline = CreatedAt.AddDays(1);

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(24)]
    [InlineData(25)]
    public void Activity_outside_the_goal_window_does_not_count(int hoursFromCreation)
    {
        var goal = NewGoal(GoalType.Experience, 15);
        var award = new EarnedXp(goal.UserId, XpSource.Quiz, Guid.NewGuid(), 15, CreatedAt.AddHours(hoursFromCreation));

        goal.RecordActivity(award);

        goal.Progress.Should().Be(0);
        goal.Status.Should().Be(GoalStatus.Active);
    }

    [Theory]
    [InlineData(GoalType.Experience, XpSource.Relay, 20, 10)]
    [InlineData(GoalType.Experience, XpSource.SummitConquest, 5, 5)]
    [InlineData(GoalType.Quizzes, XpSource.Quiz, 0, 1)]
    [InlineData(GoalType.Quizzes, XpSource.Social, 10, 0)]
    [InlineData(GoalType.SocialChallenges, XpSource.Social, 10, 1)]
    [InlineData(GoalType.LocationChallenges, XpSource.Location, 10, 1)]
    [InlineData(GoalType.TreasureHunts, XpSource.TreasureHunt, 10, 1)]
    public void Only_matching_activity_contributes_to_a_goal(GoalType type, XpSource source, int xp, int progress)
    {
        var goal = NewGoal(type, 10);
        var award = new EarnedXp(goal.UserId, source, Guid.NewGuid(), xp, CreatedAt.AddHours(1));

        goal.RecordActivity(award);

        goal.Progress.Should().Be(progress);
    }

    [Fact]
    public void Reaching_the_target_records_when_the_activity_happened()
    {
        var goal = NewGoal(GoalType.Quizzes, 1);
        var award = new EarnedXp(goal.UserId, XpSource.Quiz, Guid.NewGuid(), 15, CreatedAt.AddHours(1));

        goal.RecordActivity(award);

        goal.Status.Should().Be(GoalStatus.Fulfilled);
        goal.FulfilledAt.Should().Be(award.EarnedAt);
    }

    [Fact]
    public void Lowering_the_target_to_the_current_progress_fulfills_the_goal()
    {
        var goal = NewGoal(GoalType.Experience, 30);
        goal.RecordActivity(new EarnedXp(goal.UserId, XpSource.Quiz, Guid.NewGuid(), 15, CreatedAt.AddHours(1)));
        var updatedAt = CreatedAt.AddHours(2);

        goal.Update(15, Deadline.AddDays(1), updatedAt);

        goal.Status.Should().Be(GoalStatus.Fulfilled);
        goal.FulfilledAt.Should().Be(updatedAt);
    }

    [Fact]
    public void A_target_cannot_be_lowered_past_current_progress()
    {
        var goal = NewGoal(GoalType.Experience, 30);
        goal.RecordActivity(new EarnedXp(goal.UserId, XpSource.Quiz, Guid.NewGuid(), 15, CreatedAt.AddHours(1)));

        var update = () => goal.Update(14, Deadline, CreatedAt.AddHours(2));

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void The_original_deadline_does_not_expire_a_goal_with_an_extended_deadline()
    {
        var goal = NewGoal(GoalType.Quizzes, 2);
        goal.Update(2, Deadline.AddDays(1), CreatedAt.AddHours(1));

        goal.Expire(Deadline);

        goal.Status.Should().Be(GoalStatus.Active);
    }

    [Fact]
    public void The_sixth_active_goal_is_rejected()
    {
        var userId = Guid.NewGuid();
        var goals = new List<PersonalGoal>();
        for (var index = 0; index < PersonalGoal.MaxActive; index++)
        {
            goals.Add(PersonalGoal.Create(userId, GoalType.Quizzes, 3, Deadline, CreatedAt, goals));
        }

        var create = () => PersonalGoal.Create(userId, GoalType.Quizzes, 3, Deadline, CreatedAt, goals);

        create.Should().Throw<DomainException>();
    }

    private static PersonalGoal NewGoal(GoalType type, int target)
    {
        return PersonalGoal.Create(Guid.NewGuid(), type, target, Deadline, CreatedAt, []);
    }
}
