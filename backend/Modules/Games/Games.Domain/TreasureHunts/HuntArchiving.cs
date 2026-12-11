using Games.Domain.Badges;
using Games.Domain.TreasureHuntAttempts;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

public sealed class HuntArchiving
{
    // Archives the hunt and awards a badge to each of the first three places of its leaderboard, or to everyone
    // who completed it when fewer did (P1, P2). The order is the leaderboard's: shortest duration first, and with
    // equal durations the earlier completion. hunt.Archive() accepts only a hunt not yet archived, so the badges
    // of one hunt are awarded exactly once (P4).
    public IReadOnlyList<Badge> Archive(TreasureHunt hunt, IReadOnlyList<TreasureHuntAttempt> attempts, DateTime now)
    {
        var huntAttempts = attempts.Where(attempt => attempt.HuntId == hunt.Id).ToList();
        if (huntAttempts.Any(attempt => attempt.IsInProgress()))
        {
            throw new DomainException("Potraga ne može da se arhivira dok je neki njen pokušaj u toku.");
        }

        hunt.Archive();

        return huntAttempts
            .Where(attempt => attempt.IsCompleted())
            .OrderBy(attempt => attempt.Duration())
            .ThenBy(attempt => attempt.CompletedAt)
            .ThenBy(attempt => attempt.Id)
            .Take(BadgePlace.Last)
            .Select((attempt, index) => new Badge(
                attempt.UserId, hunt.Id, hunt.Name, new BadgePlace(BadgePlace.First + index), now))
            .ToList();
    }
}
