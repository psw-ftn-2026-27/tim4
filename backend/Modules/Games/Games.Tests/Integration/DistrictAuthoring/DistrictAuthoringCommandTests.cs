using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.DistrictAuthoring;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.DistrictAuthoring;

public sealed class DistrictAuthoringCommandTests : BaseIntegrationTest
{
    public DistrictAuthoringCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task An_administrator_creates_a_district_with_five_available_challenges()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var selected = LocationChallengeSeed.UnassignedForDistrict.Select(item => item.Id)
            .Append(SocialChallengeSeed.Published.Id).ToList();
        var content = new DistrictContentDto("Severni kvart", "Igre na severu.",
            [new(45.24, 19.83), new(45.24, 19.86), new(45.48, 19.86), new(45.48, 19.83)], selected);

        using var response = await client.PostAsJsonAsync("/api/games/districts", content);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var district = context.Districts.Single(item => item.Id == id);
        district.Boundary.Select(item => item.Order).Order().Should().Equal(0, 1, 2, 3);
        district.Challenges.Select(item => item.ChallengeId).Should().BeEquivalentTo(selected);
    }

    [Fact]
    public async Task A_challenge_cannot_be_assigned_to_a_second_district()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var original = DistrictSeed.Riverside;
        var content = new DistrictContentDto("Drugi kvart", original.Description,
            original.Boundary.OrderBy(point => point.Order)
                .Select(point => new DistrictPointDto(point.Latitude, point.Longitude)).ToList(),
            original.Challenges.Select(item => item.ChallengeId).ToList());

        using var response = await client.PostAsJsonAsync("/api/games/districts", content);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Districts.Should().NotContain(item => item.Name == content.Name);
    }
}
