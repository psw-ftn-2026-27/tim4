using System.Net;
using System.Net.Http.Json;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.KeyPointAuthoring;

public class KeyPointAuthoringQueryTests : BaseIntegrationTest
{
    public KeyPointAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_the_key_points_of_their_tour_in_order_with_their_secrets()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var keyPoints = (await response.Content.ReadFromJsonAsync<List<KeyPointDto>>(JsonOptions))!;
        keyPoints.Select(point => point.Id).Should().Equal(tour.KeyPoints.Select(point => point.Id));
        keyPoints.Select(point => point.Secret).Should().Equal(tour.KeyPoints.Select(point => point.Secret));
    }

    [Fact]
    public async Task Explorer_cannot_see_the_key_points_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/mine/{TourSeed.DraftWithKeyPoints.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Author_sees_the_details_of_a_key_point_in_order_with_their_frames()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{keyPoint.Id}/details");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = (await response.Content.ReadFromJsonAsync<KeyPointWithDetailsDto>(JsonOptions))!;
        shown.ImageAddress.Should().Be(keyPoint.ImageAddress);
        shown.Details.Select(detail => detail.Id).Should().Equal(keyPoint.Details.Select(detail => detail.Id));
        shown.Details.Select(detail => (detail.Left, detail.Top, detail.Width, detail.Height)).Should().Equal(
            keyPoint.Details.Select(detail => (detail.Frame.Left, detail.Frame.Top, detail.Frame.Width, detail.Frame.Height)));
    }

    [Fact]
    public async Task Key_points_stored_before_details_existed_are_shown_without_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        RemoveStoredDetailsOfKeyPoints(tour.Id);

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var keyPoints = (await response.Content.ReadFromJsonAsync<List<KeyPointDto>>(JsonOptions))!;
        keyPoints.Select(point => point.DetailCount).Should().AllBeEquivalentTo(0);
    }

    [Fact]
    public async Task Key_point_stored_before_details_existed_is_shown_with_an_empty_list_of_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        RemoveStoredDetailsOfKeyPoints(tour.Id);

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/details");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = (await response.Content.ReadFromJsonAsync<KeyPointWithDetailsDto>(JsonOptions))!;
        shown.Details.Should().BeEmpty();
    }
}
