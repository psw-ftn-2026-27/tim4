using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// Where the tourist was at one check of their position during the session, with the time of the check.
public sealed record WalkedPosition
{
    public Location Location { get; private init; }
    public DateTime RecordedAt { get; private init; }

    private WalkedPosition()
    {
        Location = null!;
    }

    public WalkedPosition(Location location, DateTime recordedAt)
    {
        Location = location;
        RecordedAt = recordedAt;
    }
}
