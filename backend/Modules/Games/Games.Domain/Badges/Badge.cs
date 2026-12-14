using Shared.Domain;

namespace Games.Domain.Badges;

public sealed class Badge : AggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid HuntId { get; private set; }
    // A copy of the hunt's name, so the badge stays complete after the archived hunt is deleted.
    public string HuntName { get; private set; } = null!;
    public BadgePlace Place { get; private set; } = null!;
    public DateTime AwardedAt { get; private set; }

    private Badge() { }

    internal Badge(Guid userId, Guid huntId, string huntName, BadgePlace place, DateTime awardedAt)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        HuntId = huntId;
        HuntName = huntName;
        Place = place;
        AwardedAt = awardedAt;
    }

    public string Name()
    {
        return $"{Place.Title()} – {HuntName}";
    }
}
