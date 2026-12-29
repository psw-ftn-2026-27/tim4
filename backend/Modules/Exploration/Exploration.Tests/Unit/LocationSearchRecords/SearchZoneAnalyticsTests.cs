using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.LocationSearchRecords;

public class SearchZoneAnalyticsTests
{
    private static readonly Location Klisa = new(45.2950, 19.8150);
    private static readonly SearchArea NoviSad = new(45.20, 19.75, 45.35, 19.95);
    private static readonly SearchPeriod December = new(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));
    private static readonly DateTime MidDecember = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    private readonly SearchZoneAnalytics _analytics = new();

    [Fact]
    public void Zone_with_ten_searches_that_found_fewer_than_three_tours_on_average_is_underserved()
    {
        var searches = Searches(10, Klisa, resultCount: 2);

        var stats = _analytics.Analyze(searches, NoviSad, December, []);

        stats.Zones.Single().IsUnderserved.Should().BeTrue();
    }

    [Fact]
    public void Zone_with_fewer_than_ten_searches_is_not_shown()
    {
        var searches = Searches(9, Klisa, resultCount: 0);

        var stats = _analytics.Analyze(searches, NoviSad, December, []);

        stats.Zones.Should().BeEmpty();
    }

    [Fact]
    public void Zone_whose_searches_found_three_tours_on_average_is_not_shown()
    {
        var searches = Searches(10, Klisa, resultCount: 3);

        var stats = _analytics.Analyze(searches, NoviSad, December, []);

        stats.Zones.Should().BeEmpty();
    }

    [Fact]
    public void Searches_outside_the_area_or_the_period_are_not_counted()
    {
        var searches = Searches(10, Klisa, resultCount: 0)
            .Append(Search(new Location(44.80, 20.46), 0, MidDecember))
            .Append(Search(Klisa, 0, new DateTime(2026, 11, 30, 23, 0, 0, DateTimeKind.Utc)))
            .ToList();

        var stats = _analytics.Analyze(searches, NoviSad, December, []);

        stats.SearchCount.Should().Be(10);
    }

    [Fact]
    public void Zone_on_the_edge_of_the_area_is_counted_with_its_searches_outside_the_area()
    {
        var zone = SearchZone.Containing(Klisa);
        var areaEndingInTheZone = new SearchArea(45.20, 19.75, zone.Center.Latitude, 19.95);
        var insideTheArea = new Location(zone.South + SearchZone.LatitudeStep / 4, zone.Center.Longitude);
        var outsideTheArea = new Location(zone.North - SearchZone.LatitudeStep / 4, zone.Center.Longitude);
        var searches = Searches(4, insideTheArea, resultCount: 0)
            .Concat(Searches(6, outsideTheArea, resultCount: 0))
            .ToList();

        var stats = _analytics.Analyze(searches, areaEndingInTheZone, December, []);

        stats.SearchCount.Should().Be(4);
        stats.Zones.Single().SearchCount.Should().Be(10);
        stats.Zones.Single().IsUnderserved.Should().BeTrue();
    }

    [Theory]
    [InlineData(9, 1)]
    [InlineData(10, 2)]
    [InlineData(20, 3)]
    [InlineData(40, 4)]
    public void Level_of_a_zone_grows_with_its_number_of_searches(int searchCount, int level)
    {
        var result = SearchZoneAnalytics.LevelOf(searchCount);

        result.Should().Be(level);
    }

    [Fact]
    public void Zone_of_a_tour_published_in_the_period_is_covered_with_the_searches_before_and_after_it()
    {
        var tour = PublishedTourThrough(Klisa);
        var searches = new List<LocationSearchRecord>
        {
            Search(Klisa, 0, tour.PublishedAt!.Value.AddDays(-2)),
            Search(Klisa, 0, tour.PublishedAt.Value.AddDays(-1)),
            Search(Klisa, 4, tour.PublishedAt.Value.AddHours(1)),
        };
        var period = new SearchPeriod(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-7)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)));

        var stats = _analytics.Analyze(searches, NoviSad, period, [tour]);

        var coverage = stats.Zones.Single(zoneStats => zoneStats.Zone == SearchZone.Containing(Klisa)).Coverage!;
        coverage.TourId.Should().Be(tour.Id);
        coverage.SearchesBefore.Should().Be(2);
        coverage.SearchesAfter.Should().Be(1);
    }

    [Fact]
    public void Tour_published_before_the_period_covers_no_zone()
    {
        var tour = PublishedTourThrough(Klisa);
        var period = new SearchPeriod(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)));

        var stats = _analytics.Analyze([], NoviSad, period, [tour]);

        stats.Zones.Should().BeEmpty();
    }

    [Fact]
    public void Tour_created_from_a_zone_covers_it_even_without_a_key_point_there()
    {
        var zone = SearchZone.Containing(Klisa);
        var tour = PublishedTourThrough(new Location(45.2551, 19.8452), zone);
        var period = new SearchPeriod(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)));

        var stats = _analytics.Analyze([Search(Klisa, 0, tour.PublishedAt!.Value.AddHours(-1))], NoviSad, period, [tour]);

        stats.Zones.Should().Contain(zoneStats => zoneStats.Zone == zone && zoneStats.Coverage!.TourId == tour.Id);
    }

    [Fact]
    public void Covered_zone_without_a_search_in_the_period_is_not_shown()
    {
        var tour = PublishedTourThrough(Klisa);
        var period = new SearchPeriod(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)));

        var stats = _analytics.Analyze([], NoviSad, period, [tour]);

        stats.Zones.Should().BeEmpty();
    }

    [Fact]
    public void Most_used_filters_are_counted_with_tags_regardless_of_letter_case()
    {
        var searches = new List<LocationSearchRecord>
        {
            Search(Klisa, 0, MidDecember, [TourDifficulty.Easy], ["istorija"], null, 500),
            Search(Klisa, 0, MidDecember, [TourDifficulty.Easy, TourDifficulty.Hard], ["Istorija", "grad"], null, 500),
            Search(Klisa, 0, MidDecember, [TourDifficulty.Hard], ["grad"], 100, null),
            Search(Klisa, 0, MidDecember, [], ["istorija"], null, null),
        };

        var stats = _analytics.Analyze(searches, NoviSad, December, []);

        stats.TopTags[0].Should().Be(new TagUsage("istorija", 3));
        stats.TopDifficulties.Should().Equal(new DifficultyUsage(TourDifficulty.Easy, 2), new DifficultyUsage(TourDifficulty.Hard, 2));
        stats.TopPriceRanges[0].Should().Be(new PriceRangeUsage(null, 500, 2));
    }

    [Fact]
    public void Weekly_trend_has_every_week_of_the_period_from_its_first_monday()
    {
        var searches = new List<LocationSearchRecord>
        {
            Search(Klisa, 0, new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc)),
            Search(Klisa, 0, new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc)),
            Search(Klisa, 0, new DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc)),
        };

        var details = _analytics.Describe(searches, SearchZone.Containing(Klisa), December);

        details.WeeklyTrend.Select(week => week.WeekStart).Should().Equal(
            new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 14),
            new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 28));
        details.WeeklyTrend.Select(week => week.Count).Should().Equal(2, 0, 0, 1, 0);
    }

    private static List<LocationSearchRecord> Searches(int count, Location center, int resultCount) =>
        Enumerable.Range(0, count).Select(_ => Search(center, resultCount, MidDecember)).ToList();

    private static LocationSearchRecord Search(Location center, int resultCount, DateTime searchedAt,
        List<TourDifficulty>? difficulties = null, List<string>? tags = null, long? priceFrom = null, long? priceTo = null)
    {
        var criteria = new LocationSearchCriteria(null, difficulties, tags, null, priceFrom, priceTo, null, null);
        return new LocationSearchRecord(Guid.NewGuid(), center, 2, criteria, resultCount, searchedAt);
    }

    // Publish sets the moment to now, so the periods of these tests are chosen around today.
    private static Tour PublishedTourThrough(Location firstKeyPoint, SearchZone? sourceZone = null)
    {
        var tour = new Tour(Guid.NewGuid(), "Tura", new string('o', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        if (sourceZone is not null)
        {
            tour.MarkAsCreatedFrom(sourceZone);
        }
        tour.AddTransportTime(TransportMode.Walking, 30);
        tour.AddKeyPoint(new KeyPoint("Prva", "Opis.", "/images/a.jpg", null, firstKeyPoint, true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Opis.", "/images/b.jpg", null, new Location(45.2551, 19.8452), true), 1);
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);
        return tour;
    }
}
