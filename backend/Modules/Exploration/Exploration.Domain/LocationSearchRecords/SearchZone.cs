using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.LocationSearchRecords;

// One square of about 1 km² on a fixed grid over the map. Rows are equal steps of latitude. A
// degree of longitude gets shorter toward the poles, so the width of a column in degrees is
// computed from the middle latitude of its row, which keeps every zone about 1 km wide.
public sealed record SearchZone
{
    public const double SideInKm = 1;
    private const double KmPerDegreeOfLatitude = 111.32;
    public const double LatitudeStep = SideInKm / KmPerDegreeOfLatitude;

    // The rows whose whole height lies between -90 and 90 degrees.
    private static readonly int MinimumRow = (int)Math.Ceiling(-90 / LatitudeStep);
    private static readonly int MaximumRow = (int)Math.Floor(90 / LatitudeStep) - 1;

    public int Row { get; private init; }
    public int Column { get; private init; }

    private SearchZone() { }

    public SearchZone(int row, int column)
    {
        if (row < MinimumRow || row > MaximumRow)
        {
            throw new DomainException("Zona pretrage je van mape.");
        }
        if (column < MinimumColumn(row) || column > MaximumColumn(row))
        {
            throw new DomainException("Zona pretrage je van mape.");
        }

        Row = row;
        Column = column;
    }

    public double South => Row * LatitudeStep;
    public double North => South + LatitudeStep;
    public double West => Column * LongitudeStep(Row);
    public double East => West + LongitudeStep(Row);
    public Location Center => new((South + North) / 2, (West + East) / 2);

    // The thin strips at the edges of the map that are not a whole zone belong to the nearest zone.
    public static SearchZone Containing(Location location)
    {
        var row = Math.Clamp((int)Math.Floor(location.Latitude / LatitudeStep), MinimumRow, MaximumRow);
        var column = Math.Clamp((int)Math.Floor(location.Longitude / LongitudeStep(row)),
            MinimumColumn(row), MaximumColumn(row));
        return new SearchZone(row, column);
    }

    public bool Contains(Location location) => Containing(location) == this;

    // The width in degrees of longitude of about 1 km at the given latitude.
    public static double LongitudeStepAt(double latitude) => LatitudeStep / Math.Cos(latitude * Math.PI / 180);

    private static double LongitudeStep(int row) => LongitudeStepAt((row + 0.5) * LatitudeStep);

    private static int MinimumColumn(int row) => (int)Math.Ceiling(-180 / LongitudeStep(row));

    private static int MaximumColumn(int row) => (int)Math.Floor(180 / LongitudeStep(row)) - 1;
}
