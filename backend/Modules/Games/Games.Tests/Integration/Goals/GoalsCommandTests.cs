using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Goals;
using Games.Domain.PersonalGoals;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.Goals;

public sealed class GoalsCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/goals";

    public GoalsCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_creates_a_goal_and_reuses_a_slot_when_another_goal_has_expired()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var deadline = DateTimeOffset.UtcNow.AddDays(1);
        var dto = new CreateGoalDto(GoalType.Experience, 50, deadline);

        using var response = await client.PostAsJsonAsync(Url, dto, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var goal = context.PersonalGoals.Single(item => item.Id == id);
        goal.UserId.Should().Be(WellKnownUsers.Explorer);
        goal.Target.Should().Be(dto.Target);
        goal.Progress.Should().Be(0);
        goal.Deadline.Should().BeCloseTo(deadline.UtcDateTime, TimeSpan.FromMilliseconds(1));
        context.PersonalGoals.Single(item => item.Id == PersonalGoalSeed.ExplorerOverdueLocationGoal.Id)
            .Status.Should().Be(GoalStatus.Expired);
    }

    [Fact]
    public async Task Explorer_can_change_the_deadline_and_target_of_an_active_goal()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var goal = PersonalGoalSeed.ExplorerQuizGoal;
        var dto = new UpdateGoalDto(3, goal.Deadline.AddDays(2));

        using var response = await client.PutAsJsonAsync($"{Url}/{goal.Id}", dto, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var persisted = context.PersonalGoals.Single(item => item.Id == goal.Id);
        persisted.Target.Should().Be(dto.Target);
        persisted.Deadline.Should().Be(dto.Deadline.UtcDateTime);
    }

    [Fact]
    public async Task Explorer_cannot_change_someone_elses_goal()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var goal = PersonalGoalSeed.SecondExplorerTreasureGoal;

        using var response = await client.PutAsJsonAsync($"{Url}/{goal.Id}",
            new UpdateGoalDto(3, goal.Deadline), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.PersonalGoals.Single(item => item.Id == goal.Id).Target.Should().Be(goal.Target);
    }

    [Fact]
    public async Task Explorer_can_delete_an_active_goal()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var id = PersonalGoalSeed.ExplorerQuizGoal.Id;

        using var response = await client.DeleteAsync($"{Url}/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.PersonalGoals.Any(item => item.Id == id).Should().BeFalse();
    }
}
