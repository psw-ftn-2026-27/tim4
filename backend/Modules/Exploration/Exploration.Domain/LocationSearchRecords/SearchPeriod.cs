using Shared.Domain.Exceptions;

namespace Exploration.Domain.LocationSearchRecords;

// Whole days, both included. The searches are stored in UTC, so the days are UTC days.
public sealed record SearchPeriod
{
    public DateOnly From { get; }
    public DateOnly To { get; }

    public SearchPeriod(DateOnly from, DateOnly to)
    {
        if (from > to)
        {
            throw new DomainException("Početak perioda ne može biti posle njegovog kraja.");
        }

        From = from;
        To = to;
    }

    public DateTime Start => From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    // The first moment after the period, so a search is in it when Start <= time < End.
    public DateTime End => To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    public bool Contains(DateTime time) => time >= Start && time < End;
}
