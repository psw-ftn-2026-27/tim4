using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// The conditions under which a place is open. A condition that was not entered does not limit it.
public sealed record Availability
{
    private readonly List<Season> _seasons = [];
    private readonly List<OpeningHours> _openingHours = [];

    // The parts of the year when the place is open, such as the summer and the New Year holidays.
    public IReadOnlyList<Season> Seasons => _seasons;

    // When any hours are entered, a day of the week without hours is closed.
    public IReadOnlyList<OpeningHours> OpeningHours => _openingHours;

    // Closed until the author changes it, whatever the season and the hours say.
    public bool IsTemporarilyClosed { get; private init; }

    private Availability() { }

    public Availability(IReadOnlyList<Season> seasons, IReadOnlyList<OpeningHours> openingHours, bool isTemporarilyClosed)
    {
        if (seasons.Where((season, index) => seasons.Skip(index + 1).Any(season.Overlaps)).Any())
        {
            throw new DomainException("Periodi sezone ne smeju da se preklapaju.");
        }
        if (openingHours.DistinctBy(hours => hours.Day).Count() != openingHours.Count)
        {
            throw new DomainException("Za jedan dan u nedelji može se uneti samo jedno radno vreme.");
        }

        _seasons.AddRange(seasons);
        _openingHours.AddRange(openingHours);
        IsTemporarilyClosed = isTemporarilyClosed;
    }

    // The moment is in local time. Hours that run past midnight belong to the day they started on, so
    // the last night of a season is open until its end.
    public bool IsOpenAt(DateTime moment)
    {
        var today = DateOnly.FromDateTime(moment);
        if (IsTemporarilyClosed)
        {
            return false;
        }
        if (_openingHours.Count == 0)
        {
            return IsInSeason(today);
        }

        return IsOpenSince(today, moment) || IsOpenSince(today.AddDays(-1), moment);
    }

    // Whether a visitor who arrives at the given moment finds the place open and can stay that long.
    public bool IsOpenFor(DateTime arrival, TimeSpan stay) =>
        ReasonUnavailableFor(arrival, stay) is null;

    // Null when the place is open for the whole stay. Only the arrival and the end of the stay are
    // checked: a place open all day is entered as 00:00 to 23:59, so checking every moment of a stay over
    // midnight would find it closed. For the same reason both moments are taken in whole minutes. The
    // arrival is rounded to the nearest one, because a calculated 10:10 can come out as 10:09:59.9999999.
    public UnavailabilityReason? ReasonUnavailableFor(DateTime arrival, TimeSpan stay)
    {
        if (IsTemporarilyClosed)
        {
            return UnavailabilityReason.TemporarilyClosed;
        }
        var arrivalMinute = ToNearestMinute(arrival);
        if (!IsOpenAt(arrivalMinute))
        {
            return IsInSeason(DateOnly.FromDateTime(arrivalMinute))
                ? UnavailabilityReason.OutsideOpeningHours
                : UnavailabilityReason.OutOfSeason;
        }

        return IsOpenAt(arrivalMinute + stay) ? null : UnavailabilityReason.ClosesBeforeStayEnds;
    }

    private static DateTime ToNearestMinute(DateTime moment)
    {
        var shifted = moment.AddTicks(TimeSpan.TicksPerMinute / 2);
        return shifted.AddTicks(-(shifted.Ticks % TimeSpan.TicksPerMinute));
    }

    private bool IsOpenSince(DateOnly openingDate, DateTime moment) =>
        IsInSeason(openingDate) && _openingHours.Any(hours => hours.Includes(openingDate, moment));

    private bool IsInSeason(DateOnly date) =>
        _seasons.Count == 0 || _seasons.Any(season => season.Includes(date));

    internal Availability Copy() => Copy(IsTemporarilyClosed);

    internal Availability CloseTemporarily() => Copy(true);

    private Availability Copy(bool isTemporarilyClosed) =>
        new(
            _seasons.Select(season => season with { }).ToList(),
            _openingHours.Select(hours => hours with { }).ToList(),
            isTemporarilyClosed);
}
