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
        var obstacle = FindObstacle(execution, touristsExecutions, isPurchased, now);
        if (obstacle is not null)
        {
            throw new DomainException(obstacle);
        }

        execution.Resume(now);
    }

    // Answers the same rules without changing the session, so the history can offer resuming only where
    // it would succeed.
    public bool CanResume(TourExecution execution, IReadOnlyList<TourExecution> touristsExecutions, bool isPurchased,
        DateTime now)
    {
        return execution.Status == TourExecutionStatus.Abandoned
            && FindObstacle(execution, touristsExecutions, isPurchased, now) is null;
    }

    // The message for the tourist, or null when nothing stands in the way.
    private static string? FindObstacle(TourExecution execution, IReadOnlyList<TourExecution> touristsExecutions,
        bool isPurchased, DateTime now)
    {
        // A refunded tour is no longer the tourist's, the same as when a tour is started.
        if (!isPurchased)
        {
            return "Možete da nastavite samo turu koju ste kupili.";
        }
        if (touristsExecutions.Any(other => other.Status == TourExecutionStatus.InProgress))
        {
            return "Već vam je u toku jedna tura.";
        }
        if (touristsExecutions.Any(other => other.TourId == execution.TourId && other.StartedAt > execution.StartedAt))
        {
            return "Možete da nastavite samo poslednju izvedbu ove ture.";
        }
        // Such a session was abandoned because every place left in its plan was closed.
        if (execution.Plan is not null && execution.RemainingStops().Count == 0)
        {
            return "Ova tura nema više mesta koja možete da obiđete, pa ne može da se nastavi.";
        }
        if (now - execution.LastActivityAt > ResumableFor)
        {
            return "Turu možete da nastavite najviše 7 dana od poslednje aktivnosti.";
        }

        return null;
    }
}
