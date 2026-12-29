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

    public bool Contains(Location location) =>
        location.Latitude >= South && location.Latitude <= North
        && location.Longitude >= West && location.Longitude <= East;
}
