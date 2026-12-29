using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// A part of the year that repeats every year, first and last day included. A season whose start is
// later in the year than its end runs over New Year.
public sealed record Season
{
    // A leap year, so that February 29 is a day a season can start or end on.
    private const int LeapYear = 2000;

    public int StartMonth { get; private init; }
    public int StartDay { get; private init; }
    public int EndMonth { get; private init; }
    public int EndDay { get; private init; }

    private Season() { }

    public Season(int startMonth, int startDay, int endMonth, int endDay)
    {
        if (!IsDayOfYear(startMonth, startDay) || !IsDayOfYear(endMonth, endDay))
        {
            throw new DomainException("Početak i kraj sezone moraju biti postojeći dani u godini.");
        }

        StartMonth = startMonth;
        StartDay = startDay;
        EndMonth = endMonth;
        EndDay = endDay;
    }

    public bool Includes(DateOnly date)
    {
        var start = (StartMonth, StartDay);
        var end = (EndMonth, EndDay);
        var day = (date.Month, date.Day);
        var isFromStart = day.CompareTo(start) >= 0;
        var isUntilEnd = day.CompareTo(end) <= 0;

        return start.CompareTo(end) <= 0 ? isFromStart && isUntilEnd : isFromStart || isUntilEnd;
    }

    // Two seasons share a day exactly when one of them includes the first day of the other.
    public bool Overlaps(Season other) =>
        Includes(new DateOnly(LeapYear, other.StartMonth, other.StartDay))
        || other.Includes(new DateOnly(LeapYear, StartMonth, StartDay));

    private static bool IsDayOfYear(int month, int day) =>
        month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(LeapYear, month);
}
