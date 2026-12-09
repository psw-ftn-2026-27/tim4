using Shared.Domain;

namespace Games.Domain.Experience;

public sealed class EarnedXp : AggregateRoot
{
    public Guid UserId { get; private set; }
    public XpSource Source { get; private set; }
    public Guid SourceId { get; private set; }
    public int Xp { get; private set; }
    public DateTime EarnedAt { get; private set; }

    private EarnedXp() { }

    public EarnedXp(Guid userId, XpSource source, Guid sourceId, int xp, DateTime earnedAt)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        Source = source;
        SourceId = sourceId;
        Xp = xp;
        EarnedAt = earnedAt;
    }
}
