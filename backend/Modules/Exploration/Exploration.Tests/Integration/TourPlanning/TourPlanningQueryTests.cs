using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourPlanning;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourPlanning;

public class TourPlanningQueryTests : BaseIntegrationTest
{
    // An offset the server is unlikely to run in, so a plan in the server's time zone would be noticed.
    private static readonly DateTimeOffset Departure = DateTimeOffset.UtcNow.AddDays(30).ToOffset(TimeSpan.FromHours(9));

    public TourPlanningQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Buyer_gets_the_whole_plan_for_the_chosen_departure()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedVineyardsByBicycleEasy;

        var plan = await client.GetFromJsonAsync<TourPlanDto>(PlanUrl(tour), JsonOptions);

        plan!.Rating.Should().Be(StoryRating.Complete);
        plan.Details!.Stops.Select(stop => stop.KeyPointId).Should().Equal(tour.KeyPoints.Select(keyPoint => keyPoint.Id));
        plan.Details.Stops.Should().OnlyContain(stop => stop.Outcome == PlannedStopOutcome.Kept);
        plan.Details.Stops[0].Arrival.Should().Be(Departure.DateTime);
        plan.Details.DurationInMinutes.Should().Be(tour.TransportTimes[0].Minutes);
    }

    [Fact]
    public async Task Buyer_sees_which_places_of_the_plan_were_reported_as_closed_on_the_day_of_the_departure()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedMonasteries;
        var departure = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddMinutes(1).ToString("O"));

        var plan = await client.GetFromJsonAsync<TourPlanDto>($"/api/exploration/tours/{tour.Id}/plan?departure={departure}&transport=Car", JsonOptions);

        plan!.Details!.Reports.Should().ContainSingle().Which.PlaceId.Should().Be(tour.KeyPoints[0].Id);
    }

    [Fact]
    public async Task Place_the_tourist_omits_is_left_out_of_the_plan_as_reported()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedMonasteries;

        var plan = await client.GetFromJsonAsync<TourPlanDto>($"{PlanUrl(tour)}&omittedPlaceIds={tour.KeyPoints[0].Id}", JsonOptions);

        plan!.Details!.Stops[0].Outcome.Should().Be(PlannedStopOutcome.Dropped);
        plan.Details.Stops[0].Reason.Should().Be(UnavailabilityReason.ReportedClosed);
    }

    [Fact]
    public async Task Tourist_who_did_not_buy_the_tour_sees_only_the_rating_and_the_missing_essential_key_points()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        var plan = await client.GetFromJsonAsync<TourPlanDto>(PlanUrl(TourSeed.PublishedZrenjaninWithClosedEssentialKeyPoint), JsonOptions);

        plan!.Rating.Should().Be(StoryRating.Incomplete);
        plan.MissingKeyPoints.Should().BeEquivalentTo(new MissingKeyPointsDto([TourSeed.PublishedZrenjaninWithClosedEssentialKeyPoint.KeyPoints[1].Name], 1));
        plan.Details.Should().BeNull();
    }

    [Fact]
    public async Task Buyer_can_plan_an_archived_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var plan = await client.GetFromJsonAsync<TourPlanDto>(PlanUrl(TourSeed.ArchivedOldTownWalk), JsonOptions);

        plan!.Details.Should().NotBeNull();
    }

    [Fact]
    public async Task Tourist_who_did_not_buy_an_archived_tour_cannot_plan_it()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        var response = await client.GetAsync(PlanUrl(TourSeed.ArchivedOldTownWalk));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_plan_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(PlanUrl(TourSeed.PublishedVineyardsByBicycleEasy));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_plan_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(PlanUrl(TourSeed.PublishedVineyardsByBicycleEasy));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string PlanUrl(Tour tour) =>
        $"/api/exploration/tours/{tour.Id}/plan?departure={Uri.EscapeDataString(Departure.ToString("O"))}&transport={tour.TransportTimes[0].Transport}";
}
