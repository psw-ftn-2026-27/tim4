namespace Exploration.Domain.TourExecutions;

// A key point the session has reached, with the time it was reached. WasChallengeSolvedWhenReached
// tells whether the key point's challenge was already solved at that moment; it is null for a key point
// without a challenge, and for key points reached before this was recorded.
public sealed record ReachedKeyPoint
{
    public Guid KeyPointId { get; private init; }
    public DateTime ReachedAt { get; private init; }
    public bool? WasChallengeSolvedWhenReached { get; private init; }

    private ReachedKeyPoint() { }

    public ReachedKeyPoint(Guid keyPointId, DateTime reachedAt, bool? wasChallengeSolvedWhenReached)
    {
        KeyPointId = keyPointId;
        ReachedAt = reachedAt;
        WasChallengeSolvedWhenReached = wasChallengeSolvedWhenReached;
    }
}
