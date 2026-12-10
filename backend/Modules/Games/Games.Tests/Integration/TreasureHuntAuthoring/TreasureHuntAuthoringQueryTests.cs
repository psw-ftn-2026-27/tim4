using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntAuthoring;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntAuthoring;

public sealed class TreasureHuntAuthoringQueryTests : BaseIntegrationTest
{
    public TreasureHuntAuthoringQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Hunt_details_return_the_challenges_ordered_by_their_order_number()
    {
        var seeded = TreasureHuntSeed.DraftFortressHunt;
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var details = await client.GetFromJsonAsync<TreasureHuntDetailsDto>(
            $"/api/games/treasure-hunts/{seeded.Id}", JsonOptions);

        details!.Quiz.Questions.Select(question => question.Id)
            .Should().Equal(seeded.Quiz.Questions.Select(question => question.Id));
        details.LocationChallenges.Should().BeEquivalentTo(
            seeded.LocationChallenges.OrderBy(challenge => challenge.OrderNumber).Select(challenge =>
                new HuntLocationChallengeDto(
                    challenge.OrderNumber,
                    challenge.StartLatitude,
                    challenge.StartLongitude,
                    challenge.HiddenLocations
                        .Select(point => new HuntHiddenLocationDto(
                            point.PointId, point.Latitude, point.Longitude, point.ImageAddress))
                        .ToList())),
            options => options.WithStrictOrdering().WithoutStrictOrderingFor(challenge => challenge.HiddenLocations));
    }
}
