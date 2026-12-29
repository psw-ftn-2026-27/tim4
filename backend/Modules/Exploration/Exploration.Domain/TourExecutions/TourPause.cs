namespace Exploration.Domain.TourExecutions;

// The time a session stood abandoned before the tourist resumed it. It is not part of the walk, so it
// counts neither in the session's duration nor in its walked distance.
public sealed record TourPause
{
    public DateTime AbandonedAt { get; private init; }
    public DateTime ResumedAt { get; private init; }

    private TourPause() { }

    public TourPause(DateTime abandonedAt, DateTime resumedAt)
    {
        AbandonedAt = abandonedAt;
        ResumedAt = resumedAt;
    }
}
