using System.Net;
using System.Net.Http.Json;
using Exploration.Application.AlternativeAuthoring;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.AlternativeAuthoring;

public class AlternativeAuthoringQueryTests : BaseIntegrationTest
{
    public AlternativeAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_the_alternatives_of_a_key_point_in_order_of_priority()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{keyPoint.Id}/alternatives");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = (await response.Content.ReadFromJsonAsync<List<AlternativeDto>>(JsonOptions))!;
        shown.Should().Equal(keyPoint.Alternatives.Select(alternative => new AlternativeDto(
            alternative.Id, alternative.Name, alternative.Location.Latitude, alternative.Location.Longitude, alternative.Story)));
    }

    [Fact]
    public async Task Explorer_cannot_see_the_alternatives_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/alternatives");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
