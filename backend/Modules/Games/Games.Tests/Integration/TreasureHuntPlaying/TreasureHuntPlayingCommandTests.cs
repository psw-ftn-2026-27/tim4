using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntPlaying;
using Games.Domain.Experience;
using Games.Domain.TreasureHuntAttempts;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Jobs.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntPlaying;

public sealed class TreasureHuntPlayingCommandTests : BaseIntegrationTest
{
    private const string Address = "/api/games/treasure-hunts";

    public TreasureHuntPlayingCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_starts_a_free_hunt_at_its_start_point_and_the_attempt_is_stored_with_its_start_time()
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var requestedAt = DateTime.UtcNow;

        using var response = await client.PostAsJsonAsync($"{Address}/{hunt.Id}/attempt",
            new HuntPositionDto(hunt.StartPoint().Latitude, hunt.StartPoint().Longitude), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var attempt = context.TreasureHuntAttempts.Single(attempt =>
            attempt.HuntId == hunt.Id && attempt.UserId == WellKnownUsers.SecondExplorer);
        attempt.StartedAt.Should().BeOnOrAfter(requestedAt.AddSeconds(-1));
        attempt.Status.Should().Be(TreasureHuntAttemptStatus.InProgress);
    }

    [Fact]
    public async Task Starting_far_from_the_start_point_is_rejected_and_no_attempt_is_stored()
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var attemptCountBefore = arrangeContext.TreasureHuntAttempts.Count();

        using var response = await client.PostAsJsonAsync($"{Address}/{hunt.Id}/attempt",
            new HuntPositionDto(hunt.StartPoint().Latitude + 0.01, hunt.StartPoint().Longitude), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts.Count().Should().Be(attemptCountBefore);
    }

    [Fact]
    public async Task Starting_a_hunt_that_does_not_exist_is_rejected()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var attemptCountBefore = arrangeContext.TreasureHuntAttempts.Count();

        using var response = await client.PostAsJsonAsync($"{Address}/{Guid.NewGuid()}/attempt",
            new HuntPositionDto(45.2441, 19.8508), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts.Count().Should().Be(attemptCountBefore);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_start_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator") : Factory.CreateClient();

        using var response = await client.PostAsJsonAsync($"{Address}/{hunt.Id}/attempt",
            new HuntPositionDto(hunt.StartPoint().Latitude, hunt.StartPoint().Longitude), JsonOptions);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Answer_to_a_hunt_quiz_question_is_stored_in_the_attempt()
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        var question = hunt.Quiz.Questions[0];
        var attemptId = TreasureHuntAttemptSeed.ExplorerDanubeAttemptAtQuiz.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.PostAsJsonAsync(
            $"{Address}/{hunt.Id}/attempt/questions/{question.Id}/answer", new HuntQuestionAnswerDto([0]), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var answer = context.TreasureHuntAttempts.Single(attempt => attempt.Id == attemptId).QuizAnswers
            .Should().ContainSingle().Subject;
        answer.QuestionId.Should().Be(question.Id);
        answer.IsCorrect.Should().BeTrue();
    }

    [Fact]
    public async Task Answering_a_question_out_of_order_is_rejected_and_no_answer_is_stored()
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        var attemptId = TreasureHuntAttemptSeed.ExplorerDanubeAttemptAtQuiz.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.PostAsJsonAsync(
            $"{Address}/{hunt.Id}/attempt/questions/{hunt.Quiz.Questions[1].Id}/answer",
            new HuntQuestionAnswerDto([0]), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts.Single(attempt => attempt.Id == attemptId).QuizAnswers.Should().BeEmpty();
    }

    [Fact]
    public async Task Answering_in_a_hunt_that_was_not_started_is_rejected()
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        using var response = await client.PostAsJsonAsync(
            $"{Address}/{hunt.Id}/attempt/questions/{hunt.Quiz.Questions[0].Id}/answer",
            new HuntQuestionAnswerDto([0]), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts
            .Any(attempt => attempt.HuntId == hunt.Id && attempt.UserId == WellKnownUsers.SecondExplorer)
            .Should().BeFalse();
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_answer_a_hunt_quiz_question(bool signedIn, HttpStatusCode expected)
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator") : Factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            $"{Address}/{hunt.Id}/attempt/questions/{hunt.Quiz.Questions[0].Id}/answer",
            new HuntQuestionAnswerDto([0]), JsonOptions);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Explorer_finds_the_last_point_and_the_hunt_is_completed_and_its_xp_is_recorded()
    {
        var hunt = TreasureHuntSeed.RetiredCastleHunt;
        var lastPoint = hunt.LocationChallenges[^1].HiddenLocations[0];
        var attemptId = TreasureHuntAttemptSeed.SecondExplorerCastleAttemptAtLastChallenge.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var awardCountBefore = arrangeContext.XpAwards.Count();

        using var response = await client.PostAsJsonAsync($"{Address}/{hunt.Id}/attempt/points/{lastPoint.PointId}/check",
            new HuntPositionDto(lastPoint.Latitude, lastPoint.Longitude), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts.Single(attempt => attempt.Id == attemptId).Status
            .Should().Be(TreasureHuntAttemptStatus.Completed);
        context.XpAwards.Count().Should().Be(awardCountBefore + 1);
        context.XpAwards.Single(award => award.UserId == WellKnownUsers.SecondExplorer
                && award.Source == XpSource.TreasureHunt && award.SourceId == hunt.Id)
            .Xp.Should().Be(hunt.XpReward);
    }

    [Fact]
    public async Task Point_found_too_far_away_is_rejected_and_the_hunt_stays_in_progress()
    {
        var hunt = TreasureHuntSeed.RetiredCastleHunt;
        var lastPoint = hunt.LocationChallenges[^1].HiddenLocations[0];
        var attemptId = TreasureHuntAttemptSeed.SecondExplorerCastleAttemptAtLastChallenge.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var awardCountBefore = arrangeContext.XpAwards.Count();

        using var response = await client.PostAsJsonAsync($"{Address}/{hunt.Id}/attempt/points/{lastPoint.PointId}/check",
            new HuntPositionDto(lastPoint.Latitude + 0.01, lastPoint.Longitude), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts.Single(attempt => attempt.Id == attemptId).Status
            .Should().Be(TreasureHuntAttemptStatus.InProgress);
        context.XpAwards.Count().Should().Be(awardCountBefore);
    }

    [Fact]
    public async Task Finding_a_point_in_a_hunt_that_was_not_started_is_rejected()
    {
        var hunt = TreasureHuntSeed.RetiredCastleHunt;
        var lastPoint = hunt.LocationChallenges[^1].HiddenLocations[0];
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var awardCountBefore = arrangeContext.XpAwards.Count();

        using var response = await client.PostAsJsonAsync($"{Address}/{hunt.Id}/attempt/points/{lastPoint.PointId}/check",
            new HuntPositionDto(lastPoint.Latitude, lastPoint.Longitude), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.XpAwards.Count().Should().Be(awardCountBefore);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_find_a_hunt_point(bool signedIn, HttpStatusCode expected)
    {
        var hunt = TreasureHuntSeed.RetiredCastleHunt;
        var lastPoint = hunt.LocationChallenges[^1].HiddenLocations[0];
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator") : Factory.CreateClient();

        using var response = await client.PostAsJsonAsync($"{Address}/{hunt.Id}/attempt/points/{lastPoint.PointId}/check",
            new HuntPositionDto(lastPoint.Latitude, lastPoint.Longitude), JsonOptions);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Explorer_abandons_the_hunt_and_the_attempt_is_stored_as_abandoned()
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        var attemptId = TreasureHuntAttemptSeed.ExplorerDanubeAttemptAtQuiz.Id;
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.PostAsync($"{Address}/{hunt.Id}/attempt/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts.Single(attempt => attempt.Id == attemptId).Status
            .Should().Be(TreasureHuntAttemptStatus.Abandoned);
    }

    [Fact]
    public async Task Abandoning_a_hunt_that_was_not_started_is_rejected()
    {
        var hunt = TreasureHuntSeed.PublishedDanubeHunt;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        using var response = await client.PostAsync($"{Address}/{hunt.Id}/attempt/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts
            .Any(attempt => attempt.HuntId == hunt.Id && attempt.UserId == WellKnownUsers.SecondExplorer)
            .Should().BeFalse();
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_abandon_a_hunt(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator") : Factory.CreateClient();

        using var response = await client.PostAsync(
            $"{Address}/{TreasureHuntSeed.PublishedDanubeHunt.Id}/attempt/abandon", null);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task Deadline_job_abandons_an_attempt_whose_deadline_has_passed()
    {
        var attempt = TreasureHuntAttemptSeed.ExplorerParkAttemptPastDeadline;
        using var scope = Factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(handler => handler.Kind == TreasureHuntDeadlineHandler.DeadlineKind);

        await handler.RunAsync($"{attempt.Id}:{attempt.CurrentOrder}", string.Empty);

        using var context = Factory.CreateContext<GamesDbContext>();
        context.TreasureHuntAttempts.Single(item => item.Id == attempt.Id).Status
            .Should().Be(TreasureHuntAttemptStatus.Abandoned);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_explorer_can_add_a_hunt_to_the_cart(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator") : Factory.CreateClient();

        using var response = await client.PostAsync($"{Address}/{TreasureHuntSeed.PublishedDanubeHunt.Id}/cart", null);

        response.StatusCode.Should().Be(expected);
    }
}
