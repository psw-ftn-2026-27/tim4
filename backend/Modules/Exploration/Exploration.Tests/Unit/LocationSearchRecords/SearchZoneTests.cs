using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.LocationSearchRecords;

public class SearchZoneTests
{
    [Theory]
    [InlineData(45.2551, 19.8452)]
    [InlineData(-33.8688, 151.2093)]
    [InlineData(0, 0)]
    [InlineData(89.999, -179.999)]
    public void Zone_containing_a_location_contains_it(double latitude, double longitude)
    {
        var location = new Location(latitude, longitude);

        var zone = SearchZone.Containing(location);

        zone.Contains(location).Should().BeTrue();
    }

    [Fact]
    public void Zone_is_about_one_kilometre_on_each_side()
    {
        var zone = SearchZone.Containing(new Location(45.2551, 19.8452));

        var height = new Location(zone.South, zone.West).DistanceInKm(new Location(zone.North, zone.West));
        var width = new Location(zone.Center.Latitude, zone.West).DistanceInKm(new Location(zone.Center.Latitude, zone.East));

        height.Should().BeApproximately(SearchZone.SideInKm, 0.01);
        width.Should().BeApproximately(SearchZone.SideInKm, 0.01);
    }

    [Fact]
    public void Locations_more_than_a_zone_apart_lie_in_different_zones()
    {
        var first = SearchZone.Containing(new Location(45.2551, 19.8452));

        var second = SearchZone.Containing(new Location(45.2551 + 2 * SearchZone.LatitudeStep, 19.8452));

        second.Should().NotBe(first);
    }

    [Theory]
    [InlineData(45.2551, 19.8452)]
    [InlineData(45.3, 19.95)]
    [InlineData(-60.1, -70.2)]
    public void Area_expanded_to_whole_zones_holds_the_zones_of_its_corners_whole(double north, double east)
    {
        var area = new SearchArea(north - 0.05, east - 0.08, north, east);
        var southWestZone = SearchZone.Containing(new Location(area.South, area.West));
        var northEastZone = SearchZone.Containing(new Location(area.North, area.East));

        var expanded = area.ExpandedToWholeZones();

        expanded.Contains(new Location(southWestZone.South, southWestZone.West)).Should().BeTrue();
        expanded.Contains(new Location(northEastZone.North, northEastZone.East)).Should().BeTrue();
    }

    [Theory]
    [InlineData(int.MaxValue, 0)]
    [InlineData(0, int.MinValue)]
    public void Zone_outside_the_map_is_rejected(int row, int column)
    {
        var creation = () => new SearchZone(row, column);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Area_whose_south_is_not_below_its_north_is_rejected()
    {
        var creation = () => new SearchArea(45.3, 19.8, 45.2, 19.9);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_that_ends_before_it_starts_is_rejected()
    {
        var creation = () => new SearchPeriod(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 9));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_of_one_day_holds_the_whole_day()
    {
        var period = new SearchPeriod(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 10));

        var holdsTheLastMoment = period.Contains(new DateTime(2026, 12, 10, 23, 59, 59, DateTimeKind.Utc));

        holdsTheLastMoment.Should().BeTrue();
    }
}
