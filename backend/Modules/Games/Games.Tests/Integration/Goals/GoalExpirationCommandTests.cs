using FluentAssertions;
using Games.Application.Goals;
using Games.Domain.PersonalGoals;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Jobs.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Games.Tests.Integration.Goals;

public sealed class GoalExpirationCommandTests : BaseIntegrationTest
{
    public GoalExpirationCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Due_goal_expires_when_its_job_runs()
    {
        var goal = PersonalGoalSeed.ExplorerOverdueLocationGoal;
        using var scope = Factory.Services.CreateScope();
        var expiration = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(job => job.Kind == GoalExpirationHandler.ExpirationKind);

        await expiration.RunAsync(goal.Id.ToString(), string.Empty);

        using var context = Factory.CreateContext<GamesDbContext>();
        var persisted = context.PersonalGoals.Single(item => item.Id == goal.Id);
        persisted.Status.Should().Be(GoalStatus.Expired);
        persisted.ActiveSlot.Should().BeNull();
    }

    [Fact]
    public async Task Goal_whose_deadline_was_extended_stays_active_when_the_old_job_runs()
    {
        var goal = PersonalGoalSeed.ExplorerQuizGoal;
        using var scope = Factory.Services.CreateScope();
        var expiration = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(job => job.Kind == GoalExpirationHandler.ExpirationKind);

        await expiration.RunAsync(goal.Id.ToString(), string.Empty);

        using var context = Factory.CreateContext<GamesDbContext>();
        context.PersonalGoals.Single(item => item.Id == goal.Id).Status.Should().Be(GoalStatus.Active);
    }

    [Fact]
    public async Task A_goal_that_was_already_fulfilled_stays_fulfilled_when_an_expiration_job_runs()
    {
        var goal = PersonalGoalSeed.ExplorerFulfilledLocationGoal;
        using var scope = Factory.Services.CreateScope();
        var expiration = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(job => job.Kind == GoalExpirationHandler.ExpirationKind);

        await expiration.RunAsync(goal.Id.ToString(), string.Empty);

        using var context = Factory.CreateContext<GamesDbContext>();
        var persisted = context.PersonalGoals.Single(item => item.Id == goal.Id);
        persisted.Status.Should().Be(GoalStatus.Fulfilled);
        persisted.FulfilledAt.Should().Be(goal.FulfilledAt);
    }
}
