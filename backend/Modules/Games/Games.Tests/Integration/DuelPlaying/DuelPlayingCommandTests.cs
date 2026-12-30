using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.DuelPlaying;
using Games.Domain.Duels;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.DuelPlaying;

public sealed class DuelPlayingCommandTests : BaseIntegrationTest
{
    public DuelPlayingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static readonly OpenDuelDto OpenNearMonasteriesQuiz = new(QuizSeed.PublishedMonasteriesQuiz.Id,
        QuizSeed.PublishedMonasteriesQuiz.Location.Latitude, QuizSeed.PublishedMonasteriesQuiz.Location.Longitude);

    private static readonly JoinDuelDto JoinSeededDuelNearMonasteriesQuiz = new(
        DuelSeed.ExplorerOpenMonasteriesDuel.Code.Value,
        QuizSeed.PublishedMonasteriesQuiz.Location.Latitude, QuizSeed.PublishedMonasteriesQuiz.Location.Longitude);

    [Fact]
    public async Task Explorer_in_range_opens_a_duel_and_it_is_stored_as_open_with_a_code()
    {
        var playerId = Guid.NewGuid();
        using var client = Factory.CreateClientFor(playerId, "explorer");

        using var response = await client.PostAsJsonAsync("/api/games/duels", OpenNearMonasteriesQuiz);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var duelId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var duel = assertContext.Duels.Single(item => item.Id == duelId);
        duel.QuizId.Should().Be(QuizSeed.PublishedMonasteriesQuiz.Id);
        duel.CreatorId.Should().Be(playerId);
        duel.OpponentId.Should().BeNull();
        duel.Status.Should().Be(DuelStatus.Open);
        duel.Code.Value.Should().HaveLength(DuelCode.Length);
    }

    [Fact]
    public async Task Duel_cannot_be_opened_at_a_quiz_that_does_not_exist()
    {
        using var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        using var response = await client.PostAsJsonAsync("/api/games/duels",
            OpenNearMonasteriesQuiz with { QuizId = Guid.NewGuid() });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Duels.Count().Should().Be(DuelSeed.All.Length);
    }

    [Fact]
    public async Task Explorer_out_of_quiz_range_opens_no_duel()
    {
        var playerId = Guid.NewGuid();
        using var client = Factory.CreateClientFor(playerId, "explorer");

        using var response = await client.PostAsJsonAsync("/api/games/duels",
            OpenNearMonasteriesQuiz with { Latitude = OpenNearMonasteriesQuiz.Latitude + 1 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Duels.Should().NotContain(duel => duel.CreatorId == playerId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_open_a_duel()
    {
        using var client = Factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/games/duels", OpenNearMonasteriesQuiz);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_open_a_duel()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsJsonAsync("/api/games/duels", OpenNearMonasteriesQuiz);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Friend_enters_the_code_and_the_duel_is_stored_as_in_progress_with_them_as_the_opponent()
    {
        var friendId = Guid.NewGuid();
        var seeded = DuelSeed.ExplorerOpenMonasteriesDuel;
        using var client = Factory.CreateClientFor(friendId, "explorer");

        using var response = await client.PostAsJsonAsync("/api/games/duels/join", JoinSeededDuelNearMonasteriesQuiz);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var duelId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        duelId.Should().Be(seeded.Id);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var duel = assertContext.Duels.Include(item => item.Rounds).Single(item => item.Id == seeded.Id);
        duel.Status.Should().Be(DuelStatus.InProgress);
        duel.OpponentId.Should().Be(friendId);
        duel.Rounds.Select(round => round.Question.Text).Should()
            .Equal(QuizSeed.PublishedMonasteriesQuiz.Questions.Select(question => question.Text));
    }

    [Fact]
    public async Task Code_of_no_open_duel_leaves_every_duel_unchanged()
    {
        var friendId = Guid.NewGuid();
        var unusedCode = Enumerable.Range(0, 10_000)
            .Select(number => number.ToString("D4"))
            .First(code => DuelSeed.All.All(duel => duel.Code.Value != code));
        using var client = Factory.CreateClientFor(friendId, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var openCountBefore = arrangeContext.Duels.Count(duel => duel.Status == DuelStatus.Open);

        using var response = await client.PostAsJsonAsync("/api/games/duels/join",
            JoinSeededDuelNearMonasteriesQuiz with { Code = unusedCode });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Duels.Count(duel => duel.Status == DuelStatus.Open).Should().Be(openCountBefore);
        assertContext.Duels.Should().NotContain(duel => duel.OpponentId == friendId);
    }

    [Fact]
    public async Task Friend_out_of_quiz_range_does_not_join_the_duel()
    {
        var seeded = DuelSeed.ExplorerOpenMonasteriesDuel;
        using var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        using var response = await client.PostAsJsonAsync("/api/games/duels/join",
            JoinSeededDuelNearMonasteriesQuiz with { Latitude = JoinSeededDuelNearMonasteriesQuiz.Latitude + 1 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var duel = assertContext.Duels.Single(item => item.Id == seeded.Id);
        duel.Status.Should().Be(DuelStatus.Open);
        duel.OpponentId.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_join_a_duel()
    {
        using var client = Factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/games/duels/join", JoinSeededDuelNearMonasteriesQuiz);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_join_a_duel()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsJsonAsync("/api/games/duels/join", JoinSeededDuelNearMonasteriesQuiz);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Creator_cancels_their_open_duel_and_it_is_stored_as_cancelled()
    {
        var seeded = DuelSeed.ExplorerOpenMonasteriesDuel;
        using var client = Factory.CreateClientFor(seeded.CreatorId, "explorer");

        using var response = await client.PostAsync($"/api/games/duels/{seeded.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Duels.Single(duel => duel.Id == seeded.Id).Status.Should().Be(DuelStatus.Cancelled);
    }

    [Fact]
    public async Task Duel_that_does_not_exist_cannot_be_cancelled()
    {
        using var client = Factory.CreateClientFor(DuelSeed.ExplorerOpenMonasteriesDuel.CreatorId, "explorer");

        using var response = await client.PostAsync($"/api/games/duels/{Guid.NewGuid()}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Explorer_who_did_not_open_the_duel_leaves_it_open()
    {
        var seeded = DuelSeed.ExplorerOpenMonasteriesDuel;
        using var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        using var response = await client.PostAsync($"/api/games/duels/{seeded.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Duels.Single(duel => duel.Id == seeded.Id).Status.Should().Be(DuelStatus.Open);
    }

    [Fact]
    public async Task Anonymous_user_cannot_cancel_a_duel()
    {
        using var client = Factory.CreateClient();

        using var response = await client.PostAsync(
            $"/api/games/duels/{DuelSeed.ExplorerOpenMonasteriesDuel.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_cancel_a_duel()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync(
            $"/api/games/duels/{DuelSeed.ExplorerOpenMonasteriesDuel.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_answers_in_the_running_round_and_the_answer_is_stored()
    {
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var duelId = arrangeContext.Duels.Single(duel => duel.CreatorId == DuelSeed.RunningDuelCreatorId).Id;
        using var client = Factory.CreateClientFor(DuelSeed.RunningDuelCreatorId, "explorer");

        using var response = await client.PostAsJsonAsync($"/api/games/duels/{duelId}/answer",
            new AnswerDuelDto([0]));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var answer = assertContext.Duels.Include(duel => duel.Rounds).Single(duel => duel.Id == duelId)
            .Rounds[0].AnswerOf(DuelSeed.RunningDuelCreatorId);
        answer!.Selected.Should().Equal(0);
        answer.IsCorrect.Should().BeTrue();
    }

    [Fact]
    public async Task Explorer_who_is_not_a_participant_cannot_answer_and_nothing_is_stored()
    {
        var outsiderId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var duel = arrangeContext.Duels.Include(item => item.Rounds)
            .Single(item => item.CreatorId == DuelSeed.RunningDuelCreatorId);
        var answerCountBefore = duel.Rounds.Sum(round => round.Answers.Count);
        using var client = Factory.CreateClientFor(outsiderId, "explorer");

        using var response = await client.PostAsJsonAsync($"/api/games/duels/{duel.Id}/answer",
            new AnswerDuelDto([0]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var rounds = assertContext.Duels.Include(item => item.Rounds).Single(item => item.Id == duel.Id).Rounds;
        rounds.Sum(round => round.Answers.Count).Should().Be(answerCountBefore);
        rounds.Should().NotContain(round => round.AnswerOf(outsiderId) != null);
    }

    [Fact]
    public async Task Answer_to_a_duel_that_does_not_exist_is_not_found()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.PostAsJsonAsync($"/api/games/duels/{Guid.NewGuid()}/answer",
            new AnswerDuelDto([0]));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_answer_in_a_duel()
    {
        using var client = Factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            $"/api/games/duels/{DuelSeed.ExplorerWonMonasteriesDuel.Id}/answer", new AnswerDuelDto([0]));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_answer_in_a_duel()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsJsonAsync(
            $"/api/games/duels/{DuelSeed.ExplorerWonMonasteriesDuel.Id}/answer", new AnswerDuelDto([0]));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_surrenders_and_the_duel_is_stored_with_the_surrender()
    {
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var duelId = arrangeContext.Duels.Single(duel => duel.CreatorId == DuelSeed.RunningDuelCreatorId).Id;
        using var client = Factory.CreateClientFor(DuelSeed.RunningDuelCreatorId, "explorer");

        using var response = await client.PostAsync($"/api/games/duels/{duelId}/surrender", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var duel = assertContext.Duels.Single(item => item.Id == duelId);
        duel.SurrenderedBy.Should().Be(DuelSeed.RunningDuelCreatorId);
        duel.SurrenderedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Player_cannot_surrender_a_duel_whose_last_round_has_ended()
    {
        var seeded = DuelSeed.ExplorerWonMonasteriesDuel;
        using var client = Factory.CreateClientFor(seeded.OpponentId!.Value, "explorer");

        using var response = await client.PostAsync($"/api/games/duels/{seeded.Id}/surrender", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Duels.Single(duel => duel.Id == seeded.Id).SurrenderedBy.Should().BeNull();
    }

    [Fact]
    public async Task Duel_that_does_not_exist_cannot_be_surrendered()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.PostAsync($"/api/games/duels/{Guid.NewGuid()}/surrender", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_surrender_a_duel()
    {
        using var client = Factory.CreateClient();

        using var response = await client.PostAsync(
            $"/api/games/duels/{DuelSeed.ExplorerWonMonasteriesDuel.Id}/surrender", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_surrender_a_duel()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync(
            $"/api/games/duels/{DuelSeed.ExplorerWonMonasteriesDuel.Id}/surrender", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
