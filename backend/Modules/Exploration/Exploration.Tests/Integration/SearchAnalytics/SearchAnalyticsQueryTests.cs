using System.Net;
using System.Net.Http.Json;
using Exploration.Application.SearchAnalytics;
using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.SearchAnalytics;

public class SearchAnalyticsQueryTests : BaseIntegrationTest
{
    // Novi Sad, Sremski Karlovci and the lakes of Fruška gora, where the searches and tours are seeded.
    private const string Area = "south=45.15&west=19.70&north=45.35&east=20.00";

    private static readonly SearchZone Klisa = SearchZone.Containing(new Location(45.2950, 19.8150));
    private static readonly SearchZone Vineyards = SearchZone.Containing(new Location(45.2010, 19.9350));
    private static readonly SearchZone Telep = SearchZone.Containing(new Location(45.2400, 19.8000));

    public SearchAnalyticsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_the_searches_of_an_area_with_the_underserved_zone_and_the_zone_a_published_tour_covers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/location-searches/analytics?{Area}&{Period(60)}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchAreaAnalyticsDto>(JsonOptions);
        var inPeriod = LocationSearchRecordSeed.All.Cast<LocationSearchRecord>()
            .Where(search => search.Id != LocationSearchRecordSeed.KlisaSearchBeforeThePeriod.Id)
            .ToList();
        body!.SearchCount.Should().Be(inPeriod.Count);
        body.TopTags[0].Tag.Should().Be("istorija");
        body.TopDifficulties[0].Difficulty.Should().Be(TourDifficulty.Easy);
        body.TopPriceRanges[0].PriceTo.Should().Be(500);
        var klisa = body.Zones.Single(zone => zone.Zone.Row == Klisa.Row && zone.Zone.Column == Klisa.Column);
        klisa.IsUnderserved.Should().BeTrue();
        klisa.Coverage.Should().BeNull();
        var vineyards = body.Zones.Single(zone => zone.Zone.Row == Vineyards.Row && zone.Zone.Column == Vineyards.Column);
        vineyards.Coverage!.TourId.Should().Be(TourSeed.PublishedVineyards.Id);
        vineyards.Coverage.SearchesBefore.Should().Be(2);
        body.Zones.Should().NotContain(zone => zone.Zone.Row == Telep.Row && zone.Zone.Column == Telep.Column);
    }

    [Fact]
    public async Task Author_sees_the_details_of_a_zone_with_a_week_for_every_search()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/location-searches/zones/{Klisa.Row}/{Klisa.Column}?{Period(60)}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchZoneDetailsDto>(JsonOptions);
        body!.Zone.Row.Should().Be(Klisa.Row);
        body.TopTags[0].Tag.Should().Be("istorija");
        body.WeeklyTrend.Sum(week => week.Count).Should().Be(body.SearchCount);
        body.SearchCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Period_that_ends_before_it_starts_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var response = await client.GetAsync(
            $"/api/exploration/location-searches/analytics?{Area}&from={today:yyyy-MM-dd}&to={today.AddDays(-1):yyyy-MM-dd}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_search_analytics()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/exploration/location-searches/analytics?{Area}&{Period(60)}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string Period(int days)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return $"from={today.AddDays(-days):yyyy-MM-dd}&to={today:yyyy-MM-dd}";
    }
}
