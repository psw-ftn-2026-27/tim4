using System.Net;
using System.Net.Http.Json;
using Exploration.Application.AvailabilityAuthoring;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.AvailabilityAuthoring;

public class AvailabilityAuthoringQueryTests : BaseIntegrationTest
{
    public AvailabilityAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_the_key_points_in_order_with_marks_conditions_and_alternatives()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/availability");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = (await response.Content.ReadFromJsonAsync<List<KeyPointAvailabilityDto>>(JsonOptions))!;
        shown.Select(point => (point.Id, point.IsSecondary)).Should().Equal(tour.KeyPoints.Select(point => (point.Id, point.IsSecondary)));
        shown[0].Availability.Should().BeEquivalentTo(new AvailabilityDto(
            [new SeasonDto(5, 15, 9, 15)],
            [new OpeningHoursDto(DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(20, 30))],
            true));
        shown[1].Availability.Should().BeEquivalentTo(new AvailabilityDto([], [], false));
        shown[0].Alternatives.Select(alternative => alternative.Id).Should().Equal(tour.KeyPoints[0].Alternatives.Select(alternative => alternative.Id));
        shown[0].Alternatives[0].Availability.Seasons.Should().Equal(new SeasonDto(11, 1, 3, 1));
    }

    [Fact]
    public async Task Key_points_stored_before_availability_existed_are_essential_always_open_and_without_alternatives()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        RemoveStoredAvailabilityMarksAndAlternativesOfKeyPoints(tour.Id);

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/availability");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = (await response.Content.ReadFromJsonAsync<List<KeyPointAvailabilityDto>>(JsonOptions))!;
        shown.Should().BeEquivalentTo(tour.KeyPoints.Select(point =>
            new KeyPointAvailabilityDto(point.Id, point.Name, false, new AvailabilityDto([], [], false), [], 0, null)));
    }

    [Fact]
    public async Task Author_sees_how_many_times_a_place_was_reported_as_closed_and_when_it_was_last()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedKarlovciWithAlternative;
        var report = TourExecutionSeed.KarlovciWithSecondKeyPointReported.ClosedPlaces[0];

        var shown = await client.GetFromJsonAsync<List<KeyPointAvailabilityDto>>($"/api/exploration/tours/mine/{tour.Id}/availability", JsonOptions);

        shown!.Select(point => point.ReportCount).Should().Equal(0, 1, 0);
        shown![1].LastReportedAt.Should().BeCloseTo(report.RecordedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Explorer_cannot_see_the_availability_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/mine/{TourSeed.DraftWithAlternatives.Id}/availability");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
