using System.Net;
using System.Net.Http.Json;
using Exploration.Application.NarrationAuthoring;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.NarrationAuthoring;

public class NarrationAuthoringQueryTests : BaseIntegrationTest
{
    public NarrationAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_every_take_of_the_stories_in_their_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{narration.TourId}/narrations");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<KeyPointNarrationDto>>(JsonOptions);
        var story = body!.Single(dto => dto.Id == narration.Id);
        story.KeyPointId.Should().Be(narration.KeyPointId);
        story.Takes.Select(take => take.Id).Should().Equal(narration.Takes.Select(take => take.Id));
        story.Takes[0].TrimStartInSeconds.Should().BeNull();
        story.Takes[1].TrimStartInSeconds.Should().Be(narration.Takes[1].Trim!.StartInSeconds);
        story.Takes[1].TrimEndInSeconds.Should().Be(narration.Takes[1].Trim!.EndInSeconds);
    }

    [Fact]
    public async Task Explorer_cannot_see_the_stories_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var narration = KeyPointNarrationSeed.StationStoryWithTwoTakesSecondTrimmed;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{narration.TourId}/narrations");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
