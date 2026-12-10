using Games.Domain.TreasureHuntAttempts;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

public sealed class HuntArchiving
{
    public void Archive(TreasureHunt hunt, IReadOnlyList<TreasureHuntAttempt> attemptsInProgress)
    {
        if (attemptsInProgress.Any(attempt => attempt.HuntId == hunt.Id && attempt.IsInProgress()))
        {
            throw new DomainException("Potraga ne može da se arhivira dok je neki njen pokušaj u toku.");
        }

        hunt.Archive();
    }
}
