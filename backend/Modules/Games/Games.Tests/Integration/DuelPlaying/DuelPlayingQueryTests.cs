using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.DuelPlaying;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.DuelPlaying;

public sealed class DuelPlayingQueryTests : BaseIntegrationTest
{
    public DuelPlayingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Participant_sees_the_code_state_quiz_and_participants_of_the_duel()
    {
        var seeded = DuelSeed.ExplorerOpenMonasteriesDuel;
        using var client = Factory.CreateClientFor(seeded.CreatorId, "explorer");

        using var response = await client.GetAsync($"/api/games/duels/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var duel = await response.Content.ReadFromJsonAsync<DuelDto>(JsonOptions);
        duel!.Id.Should().Be(seeded.Id);
        duel.Code.Should().Be(seeded.Code.Value);
        duel.State.Should().Be(DuelState.Open);
        duel.QuizName.Should().Be(QuizSeed.PublishedMonasteriesQuiz.Name);
        duel.CreatorId.Should().Be(WellKnownUsers.Explorer);
        duel.CreatorEmail.Should().NotBeNullOrEmpty();
        duel.OpponentId.Should().BeNull();
    }

    [Fact]
    public async Task Explorer_who_is_not_a_participant_does_not_find_the_duel()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        using var response = await client.GetAsync($"/api/games/duels/{DuelSeed.ExplorerOpenMonasteriesDuel.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Participant_sees_the_winner_and_score_of_a_duel_whose_last_round_has_ended()
    {
        var seeded = DuelSeed.ExplorerWonMonasteriesDuel;
        using var client = Factory.CreateClientFor(seeded.OpponentId!.Value, "explorer");

        using var response = await client.GetAsync($"/api/games/duels/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var duel = await response.Content.ReadFromJsonAsync<DuelDto>(JsonOptions);
        duel!.State.Should().Be(DuelState.Finished);
        duel.WinnerId.Should().Be(WellKnownUsers.Explorer);
        duel.CreatorScore.Should().Be(2);
        duel.OpponentScore.Should().Be(0);
        duel.RoundCount.Should().Be(QuizSeed.PublishedMonasteriesQuiz.Questions.Count);
    }

    [Fact]
    public async Task Participant_does_not_see_the_correct_options_or_the_other_players_choice_while_a_round_runs()
    {
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var duelId = arrangeContext.Duels.Single(duel => duel.CreatorId == DuelSeed.RunningDuelCreatorId).Id;
        using var client = Factory.CreateClientFor(DuelSeed.RunningDuelCreatorId, "explorer");

        using var response = await client.GetAsync($"/api/games/duels/{duelId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var duel = await response.Content.ReadFromJsonAsync<DuelDto>(JsonOptions);
        duel!.State.Should().Be(DuelState.InProgress);
        var round = duel.Round!;
        round.Number.Should().Be(1);
        round.HasEnded.Should().BeFalse();
        round.Deadline.Should().NotBeNull();
        round.OtherPlayerAnswered.Should().BeTrue();
        round.OtherPlayerSelection.Should().BeNull();
        round.CorrectOptions.Should().BeNull();
        round.WinnerId.Should().BeNull();
    }
}
