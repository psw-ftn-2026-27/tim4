using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// Unlocking a story needs the tour, which knows whether the key point has a challenge, and the session,
// which knows what the tourist reached and unlocked, so the rule lives here and not in one of the two
// aggregates. The state of the challenge comes from Games as the two flags.
public sealed class StoryUnlocking
{
    public void Unlock(Tour tour, TourExecution execution, Guid keyPointId, bool isActive, bool isCompleted, DateTime now)
    {
        if (execution.TourId != tour.Id)
        {
            throw new DomainException("Ova izvedba ne pripada toj turi.");
        }
        if (!NeedsUnlocking(execution, keyPointId, tour.GetKeyPoint(keyPointId).Challenge is not null))
        {
            throw new DomainException("Priča ove tačke nije zaključana izazovom.");
        }

        if (!isActive)
        {
            execution.UnlockStory(keyPointId, StoryUnlockMethod.ChallengeInactive, now);
            return;
        }
        if (!isCompleted)
        {
            throw new DomainException("Izazov još nije rešen.");
        }

        execution.UnlockStory(keyPointId, StoryUnlockMethod.Solving, now);
    }

    public bool NeedsUnlocking(TourExecution execution, Guid keyPointId, bool hasChallenge) =>
        hasChallenge && execution.AsksForChallengeAt(keyPointId);
}
