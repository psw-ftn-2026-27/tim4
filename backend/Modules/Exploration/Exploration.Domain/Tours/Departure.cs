using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// When and how a tourist sets out on a tour. The moment is in the tourist's local time.
public sealed record Departure
{
    private const int MaximumYearsAhead = 5;

    public DateTime Moment { get; }
    public TransportMode Transport { get; }

    public Departure(DateTime moment, TransportMode? transport, DateTime now)
    {
        if (transport is null)
        {
            throw new DomainException("Izaberite način kretanja uz termin.");
        }
        // The departure is entered in whole minutes, so the current minute is not in the past yet.
        if (moment < now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute)))
        {
            throw new DomainException("Izaberite termin koji nije u prošlosti.");
        }
        if (moment > now.AddYears(MaximumYearsAhead))
        {
            throw new DomainException($"Izaberite termin u narednih {MaximumYearsAhead} godina.");
        }

        Moment = moment;
        Transport = transport.Value;
    }
}
