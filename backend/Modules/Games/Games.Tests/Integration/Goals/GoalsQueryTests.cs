using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Goals;
using Games.Domain.PersonalGoals;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.Goals;

public sealed class GoalsQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/goals";

    public GoalsQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Active_goals_belong_to_the_caller_and_have_not_reached_their_deadline()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var goals = await response.Content.ReadFromJsonAsync<List<PersonalGoalDto>>(JsonOptions);
        goals!.Select(goal => goal.Id).Should().Equal(PersonalGoalSeed.ExplorerQuizGoal.Id);
    }

    [Fact]
    public async Task History_includes_fulfilled_goals_and_goals_past_their_deadline()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.GetAsync($"{Url}/history");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = await response.Content.ReadFromJsonAsync<PageResult<PersonalGoalDto>>(JsonOptions);
        history!.Items.Should().Contain(goal => goal.Id == PersonalGoalSeed.ExplorerFulfilledLocationGoal.Id &&
            goal.Status == GoalStatus.Fulfilled);
        history.Items.Should().Contain(goal => goal.Id == PersonalGoalSeed.ExplorerOverdueLocationGoal.Id &&
            goal.Status == GoalStatus.Expired);
        history.Items.Should().NotContain(goal => goal.Id == PersonalGoalSeed.ExplorerQuizGoal.Id ||
            goal.Id == PersonalGoalSeed.SecondExplorerTreasureGoal.Id);
    }

    [Fact]
    public async Task Statistics_include_expired_goals_and_average_only_fulfilled_goals()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var fulfilled = PersonalGoalSeed.ExplorerFulfilledLocationGoal;
        var duration = (fulfilled.FulfilledAt!.Value - fulfilled.CreatedAt).TotalMinutes;

        using var response = await client.GetAsync($"{Url}/statistics");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var statistics = await response.Content.ReadFromJsonAsync<List<GoalStatisticsDto>>(JsonOptions);
        statistics.Should().Contain(new GoalStatisticsDto(GoalType.LocationChallenges, 1, 1, 50, duration));
    }
}
