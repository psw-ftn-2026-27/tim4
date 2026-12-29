using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.LocationSearchRecords;

// The part of the map an author chose, bounded by two latitudes and two longitudes.
public sealed record SearchArea
{
    public double South { get; }
    public double West { get; }
    public double North { get; }
    public double East { get; }

    public SearchArea(double south, double west, double north, double east)
    {
        // Location checks that each corner is a real place on the map.
        _ = new Location(south, west);
        _ = new Location(north, east);
        if (south >= north || west >= east)
        {
            throw new DomainException("Oblast mora imati južnu granicu ispod severne i zapadnu levo od istočne.");
        }

        South = south;
        West = west;
        North = north;
        East = east;
    }

    public static SearchArea Of(SearchZone zone) => new(zone.South, zone.West, zone.North, zone.East);

    // The area grown by one zone on every side, so that each zone the area touches lies whole inside
    // it. Columns are wider toward the poles, so the row farthest from the equator sets the width.
    public SearchArea ExpandedToWholeZones()
    {
        var farthestLatitude = Math.Min(89, Math.Max(Math.Abs(South), Math.Abs(North)) + SearchZone.LatitudeStep);
        var longitudeStep = SearchZone.LongitudeStepAt(farthestLatitude);
        return new SearchArea(
            Math.Max(-90, South - SearchZone.LatitudeStep),
            Math.Max(-180, West - longitudeStep),
            Math.Min(90, North + SearchZone.LatitudeStep),
            Math.Min(180, East + longitudeStep));
    }

    public bool Contains(Location location) =>
        location.Latitude >= South && location.Latitude <= North
        && location.Longitude >= West && location.Longitude <= East;
}
