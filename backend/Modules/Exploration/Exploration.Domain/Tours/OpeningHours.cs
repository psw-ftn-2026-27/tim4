using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// The opening hours of one day of the week. Hours whose end is earlier than their start run past
// midnight, so they end on the next day.
public sealed record OpeningHours
{
    public DayOfWeek Day { get; private init; }
    public TimeOnly Start { get; private init; }
    public TimeOnly End { get; private init; }

    private OpeningHours() { }

    public OpeningHours(DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        if (!Enum.IsDefined(day))
        {
            throw new DomainException("Radno vreme mora biti vezano za dan u nedelji.");
        }
        if (end == start)
        {
            throw new DomainException("Početak i kraj radnog vremena ne mogu biti isti.");
        }

        Day = day;
        Start = start;
        End = end;
    }

    // Whether a place that opens on the given date is still open at the moment, which can be after
    // midnight of that date.
    public bool Includes(DateOnly openingDate, DateTime moment)
    {
        var closingDate = End < Start ? openingDate.AddDays(1) : openingDate;

        return openingDate.DayOfWeek == Day
            && moment >= openingDate.ToDateTime(Start)
            && moment <= closingDate.ToDateTime(End);
    }
}
