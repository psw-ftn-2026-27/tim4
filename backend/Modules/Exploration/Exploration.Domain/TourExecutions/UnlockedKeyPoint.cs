namespace Exploration.Domain.TourExecutions;

// A key point whose story the tourist unlocked in the session, with the time and the way it was unlocked.
// The key point belongs to the tour, so the session refers to it by ID only.
public sealed record UnlockedKeyPoint
{
    public Guid KeyPointId { get; private init; }
    public DateTime UnlockedAt { get; private init; }
    public StoryUnlockMethod UnlockedBy { get; private init; }

    private UnlockedKeyPoint() { }

    public UnlockedKeyPoint(Guid keyPointId, DateTime unlockedAt, StoryUnlockMethod unlockedBy)
    {
        KeyPointId = keyPointId;
        UnlockedAt = unlockedAt;
        UnlockedBy = unlockedBy;
    }
}
