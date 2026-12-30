using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.DuelRivalry;
using Games.Domain.Duels;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.DuelRivalry;

public sealed class DuelRivalryQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/rivals";

    public DuelRivalryQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sees_the_score_of_both_players_and_the_opponents_email()
    {
        var playerId = WellKnownUsers.Explorer;
        var opponentId = WellKnownUsers.SecondExplorer;
        using var client = Factory.CreateClientFor(playerId, "explorer");
        var expected = new RivalryCalculator().Calculate(playerId, opponentId, DuelSeed.All, DateTime.UtcNow);

        using var response = await client.GetAsync($"{Url}/{opponentId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var rivalry = await response.Content.ReadFromJsonAsync<RivalryDto>(JsonOptions);
        rivalry!.OpponentId.Should().Be(opponentId);
        rivalry.OpponentEmail.Should().NotBeNullOrEmpty();
        rivalry.Player.Should().Be(ScoreDtoOf(expected.Player));
        rivalry.Opponent.Should().Be(ScoreDtoOf(expected.Opponent));
        rivalry.RecentDuels.Select(duel => duel.DuelId).Should()
            .Equal(expected.RecentDuels.Select(duel => duel.DuelId));
        rivalry.RecentDuels.Should().OnlyContain(duel => duel.QuizName == QuizSeed.PublishedMonasteriesQuiz.Name);
    }

    [Fact]
    public async Task Explorer_without_a_finished_duel_with_the_other_explorer_finds_no_score()
    {
        using var client = Factory.CreateClientFor(DuelSeed.RunningDuelCreatorId, "explorer");

        using var response = await client.GetAsync($"{Url}/{DuelSeed.RunningDuelOpponentId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_see_the_score_with_an_opponent(string? role, HttpStatusCode expected)
    {
        using var client = role is null
            ? Factory.CreateClient()
            : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        using var response = await client.GetAsync($"{Url}/{WellKnownUsers.SecondExplorer}");

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Rivals_are_only_the_opponents_from_duels_the_explorer_took_part_in()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var rivals = await response.Content.ReadFromJsonAsync<List<RivalDto>>(JsonOptions);
        var opponentIds = rivals!.Select(rival => rival.OpponentId).ToList();
        opponentIds.Should().Contain(WellKnownUsers.SecondExplorer);
        opponentIds.Should().NotContain(DuelSeed.OutsiderId);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_see_their_rivals(string? role, HttpStatusCode expected)
    {
        using var client = role is null
            ? Factory.CreateClient()
            : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        using var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(expected);
    }

    private static RivalryScoreDto ScoreDtoOf(RivalryScore score)
    {
        return new RivalryScoreDto(score.Wins, score.Losses, score.Draws, score.CorrectAnswerPercentage,
            score.AverageAnswerTime?.TotalSeconds, score.LongestStreak);
    }
}
