using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Jobs.Domain.RecurringJobs;

// A job that runs once every Interval. Each due occurrence becomes one ordinary ScheduledJob.
public sealed class RecurringJob : AggregateRoot
{
    public string Kind { get; private set; }
    public TimeSpan Interval { get; private set; }
    public DateTime NextRunAt { get; private set; }

    private RecurringJob()
    {
        Kind = null!;
    }

    public RecurringJob(string kind, TimeSpan interval, DateTime firstRunAt)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            throw new DomainException("Periodični posao mora imati vrstu.");
        }
        if (!JobKind.HasModule(kind))
        {
            throw new DomainException("Vrsta periodičnog posla mora biti u obliku <modul>.<naziv>.");
        }
        EnsurePositive(interval);

        Kind = kind;
        Interval = interval;
        NextRunAt = firstRunAt;
    }

    // The interval is defined in the module's code, so a new version of the code may change it.
    public void ChangeInterval(TimeSpan interval)
    {
        EnsurePositive(interval);

        Interval = interval;
    }

    // Moves NextRunAt to the first occurrence after now, so several missed occurrences run once.
    public void Advance(DateTime now)
    {
        if (NextRunAt > now)
        {
            throw new DomainException("Periodični posao još nije dospeo.");
        }

        var missed = (now - NextRunAt).Ticks / Interval.Ticks + 1;
        NextRunAt += TimeSpan.FromTicks(Interval.Ticks * missed);
    }

    private static void EnsurePositive(TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
        {
            throw new DomainException("Interval periodičnog posla mora biti pozitivan.");
        }
    }
}
