using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.DuelPlaying;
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
}
