using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// Starting a tour needs the tour, whether the tourist bought it, and the tourist's session in
// progress, so the rule lives here and not in one of the two aggregates.
public sealed class TourStarting
{
    // Returns the session the tourist is now in: the continued one, or a new one the caller adds. A continued
    // session keeps its own plan, so sessionStart is used only for a new session. now has the tourist's offset.
    public TourExecution Start(Tour tour, Guid touristId, bool isPurchased, TourExecution? inProgress,
        SessionStart sessionStart, DateTimeOffset now)
    {
        // Archiving takes a tour out of the offer, but its buyers keep it. Each allowed status is named,
        // so a new status never becomes startable by accident.
        if (tour.Status != TourStatus.Published && tour.Status != TourStatus.Archived)
        {
            throw new DomainException("Pokrenuti se može samo objavljena ili arhivirana tura.");
        }
        if (!isPurchased)
        {
            throw new DomainException("Možete da pokrenete samo turu koju ste kupili.");
        }

        if (inProgress is null)
        {
            var plan = sessionStart.Plan;
            if (plan is null || !plan.CanBeToured)
            {
                throw new DomainException("Turu ne možete da pokrenete, jer su sada dostupne manje od dve njene tačke.");
            }
            return new TourExecution(tour.Id, touristId, sessionStart.Location, ExecutionPlan.Of(plan), sessionStart.ClosedPlaceIds, now);
        }
        if (inProgress.TourId != tour.Id)
        {
            throw new DomainException("Već vam je u toku druga tura.");
        }

        inProgress.Continue(now.UtcDateTime);
        return inProgress;
    }
}
