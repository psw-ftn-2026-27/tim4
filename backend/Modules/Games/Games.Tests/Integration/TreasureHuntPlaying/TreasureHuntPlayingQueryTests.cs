using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntPlaying;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntPlaying;

public sealed class TreasureHuntPlayingQueryTests : BaseIntegrationTest
{
    public TreasureHuntPlayingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Leaderboard_orders_completions_by_duration()
    {
        var huntId = TreasureHuntSeed.PublishedBridgeHunt.Id;
        var expected = TreasureHuntAttemptSeed.All
            .Where(attempt => attempt.HuntId == huntId && attempt.IsCompleted())
            .OrderBy(attempt => attempt.Duration())
            .ThenBy(attempt => attempt.CompletedAt)
            .Select(attempt => attempt.UserId);
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.GetAsync($"/api/games/treasure-hunts/{huntId}/leaderboard");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var leaderboard = await response.Content.ReadFromJsonAsync<PageResult<LeaderboardEntryDto>>(JsonOptions);
        leaderboard!.Items.Select(entry => entry.UserId).Should().Equal(expected);
    }

    [Fact]
    public async Task Abandoned_attempt_is_not_on_the_leaderboard()
    {
        var huntId = TreasureHuntSeed.PublishedBridgeHunt.Id;
        var completedCount = TreasureHuntAttemptSeed.All.Count(attempt => attempt.HuntId == huntId && attempt.IsCompleted());
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.GetAsync($"/api/games/treasure-hunts/{huntId}/leaderboard");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var leaderboard = await response.Content.ReadFromJsonAsync<PageResult<LeaderboardEntryDto>>(JsonOptions);
        leaderboard!.TotalCount.Should().Be(completedCount);
        leaderboard.Items.Should().HaveCount(completedCount);
    }
}
