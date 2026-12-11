using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

public sealed class HuntStarting
{
    public TreasureHuntAttempt Start(TreasureHunt hunt, IReadOnlyList<TreasureHuntAttempt> previousAttempts,
        HuntAccess access, Guid userId, Location position, DateTime now)
    {
        var attemptsOfHunt = previousAttempts
            .Where(attempt => attempt.HuntId == hunt.Id && attempt.UserId == userId)
            .ToList();
        // An abandoned attempt blocks nothing: the explorer may start again (P4).
        if (attemptsOfHunt.Any(attempt => attempt.IsInProgress()))
        {
            throw new DomainException("Ovu potragu ste već započeli.");
        }
        if (attemptsOfHunt.Any(attempt => attempt.IsCompleted()))
        {
            throw new DomainException("Ovu potragu ste već završili.");
        }

        access.EnsureCanStart();
        return hunt.StartAttempt(userId, position, now);
    }
}
