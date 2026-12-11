using System.Net;
using System.Net.Http.Json;
using Exploration.Application.NarrationAnalytics;
using Exploration.Domain.KeyPointNarrations;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.NarrationAnalytics;

public class NarrationAnalyticsQueryTests : BaseIntegrationTest
{
    public NarrationAnalyticsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_the_listening_analytics_of_each_story_in_their_published_tour_with_the_weakest_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedVineyardsByBicycleEasy;
        var start = TourSeed.VineyardsStartStoryWithActiveTrimmedTake;
        var cellar = TourSeed.VineyardsCellarStoryWithActiveGeneratedTake;

        var response = await client.GetAsync(AnalyticsUrl(tour.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TourListeningAnalyticsDto>(JsonOptions);
        body!.KeyPoints.Select(keyPoint => keyPoint.KeyPointId).Should().Equal(start.KeyPointId, cellar.KeyPointId);
        body.KeyPoints[1].Source.Should().Be(NarrationSource.Generated);
        body.KeyPoints[0].DurationInSeconds.Should().Be(start.ActiveTake!.PlayedDurationInSeconds);
        body.KeyPoints[0].TrimStartInSeconds.Should().Be(start.ActiveTake.Trim!.StartInSeconds);
        body.KeyPoints[0].TrimEndInSeconds.Should().Be(start.ActiveTake.Trim.EndInSeconds);
        body.KeyPoints[1].TrimStartInSeconds.Should().BeNull();
        body.KeyPoints[0].StopHeatmap.Should().HaveCount(ListeningAnalytics.HeatmapParts);
        body.WeakestKeyPointId.Should().Be(start.KeyPointId);
    }

    [Fact]
    public async Task Explorer_cannot_see_the_listening_analytics_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(AnalyticsUrl(TourSeed.PublishedVineyardsByBicycleEasy.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Draft_tour_has_no_listening_analytics()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(AnalyticsUrl(TourSeed.DraftWithKeyPoints.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static string AnalyticsUrl(Guid tourId) => $"/api/exploration/tours/mine/{tourId}/listening-analytics";
}
