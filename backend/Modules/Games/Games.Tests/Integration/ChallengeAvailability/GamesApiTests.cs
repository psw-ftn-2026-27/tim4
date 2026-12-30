using FluentAssertions;
using Games.Contracts;
using Games.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ChallengeAvailability;

public sealed class GamesApiTests(GamesApiFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly ChallengeReference Quiz = new(ChallengeKind.Quiz, QuizSeed.PublishedMonasteriesQuiz.Id);
    private static readonly ChallengeReference Location = new(
        ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id);

    [Fact]
    public async Task Nearby_search_filters_unpublished_challenges_and_orders_both_types_by_distance()
    {
        using var scope = Factory.Services.CreateScope();
        var games = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var nearby = await games.FindActiveChallengesNearAsync(45.25, 19.85, 1_000);
        var widerSearch = await games.FindActiveChallengesNearAsync(45.25, 19.85, 20_000);

        nearby.Select(challenge => challenge.Challenge).Should().Equal(Location);
        nearby[0].DistanceInMeters.Should().Be(0);
        widerSearch.Select(challenge => challenge.Challenge).Should().Equal(
            Location,
            new ChallengeReference(ChallengeKind.LocationChallenge, LocationChallengeSeed.RiversideChallenge.Id),
            new ChallengeReference(ChallengeKind.LocationChallenge, LocationChallengeSeed.BridgeChallenge.Id),
            new ChallengeReference(ChallengeKind.LocationChallenge, LocationChallengeSeed.ParkChallenge.Id),
            Quiz);
    }

    [Fact]
    public async Task Progress_uses_only_completed_attempts_of_the_requested_player()
    {
        using var scope = Factory.Services.CreateScope();
        var games = scope.ServiceProvider.GetRequiredService<IGamesApi>();
        var retired = new ChallengeReference(ChallengeKind.Quiz, QuizSeed.RetiredOldTownQuiz.Id);
        var archived = new ChallengeReference(
            ChallengeKind.LocationChallenge, LocationChallengeSeed.ArchivedChallenge.Id);
        var missing = new ChallengeReference(ChallengeKind.LocationChallenge, Guid.NewGuid());

        (await games.IsChallengeActiveAsync(Quiz)).Should().BeTrue();
        (await games.IsChallengeActiveAsync(Location)).Should().BeTrue();
        (await games.IsChallengeActiveAsync(retired)).Should().BeFalse();
        (await games.IsChallengeActiveAsync(archived)).Should().BeFalse();
        (await games.IsChallengeActiveAsync(missing)).Should().BeFalse();
        (await games.GetChallengeProgressAsync(Quiz, WellKnownUsers.Explorer))
            .Should().Be(new ChallengeProgress(true, false));
        (await games.GetChallengeProgressAsync(Location, WellKnownUsers.Explorer))
            .Should().Be(new ChallengeProgress(true, false));
        (await games.GetChallengeProgressAsync(Quiz, WellKnownUsers.SecondExplorer))
            .Should().Be(new ChallengeProgress(true, true));
        (await games.GetChallengeProgressAsync(Location, WellKnownUsers.SecondExplorer))
            .Should().Be(new ChallengeProgress(true, true));
        (await games.GetChallengeProgressAsync(missing, WellKnownUsers.SecondExplorer))
            .Should().Be(new ChallengeProgress(false, false));
    }
}
