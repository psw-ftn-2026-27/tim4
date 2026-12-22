using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// Finding a detail needs the tour, which knows which details its key points have, and the session,
// which knows what the tourist reached and found, so the rule lives here and not in one of the two
// aggregates.
public sealed class DetailFinding
{
    public void Find(Tour tour, TourExecution execution, Guid keyPointId, Guid detailId, DateTime now)
    {
        if (execution.TourId != tour.Id)
        {
            throw new DomainException("Ova izvedba ne pripada toj turi.");
        }
        if (!tour.GetKeyPoint(keyPointId).HasDetail(detailId))
        {
            throw new DomainException("Ovaj detalj ne pripada toj tački ture.");
        }

        execution.FindDetail(keyPointId, detailId, now);
    }
}
