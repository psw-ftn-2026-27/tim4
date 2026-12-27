using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// Resuming an abandoned session needs the tourist's other sessions and whether the tourist still owns
// the tour, so the rule lives here and not in the aggregate.
public sealed class TourResuming
{
    private static readonly TimeSpan ResumableFor = TimeSpan.FromDays(7);

    // touristsExecutions holds every session of the tourist, the resumed one included.
    public void Resume(TourExecution execution, IReadOnlyList<TourExecution> touristsExecutions, bool isPurchased,
        DateTime now)
    {
        // A refunded tour is no longer the tourist's, the same as when a tour is started.
        if (!isPurchased)
        {
            throw new DomainException("Možete da nastavite samo turu koju ste kupili.");
        }
        if (touristsExecutions.Any(other => other.Status == TourExecutionStatus.InProgress))
        {
            throw new DomainException("Već vam je u toku jedna tura.");
        }
        if (touristsExecutions.Any(other => other.TourId == execution.TourId && other.StartedAt > execution.StartedAt))
        {
            throw new DomainException("Možete da nastavite samo poslednju izvedbu ove ture.");
        }
        if (now - execution.LastActivityAt > ResumableFor)
        {
            throw new DomainException("Turu možete da nastavite najviše 7 dana od poslednje aktivnosti.");
        }

        execution.Resume(now);
    }
}
