namespace Games.Domain.Districts;

public sealed class DistrictOwnershipChange
{
    public int Order { get; private set; }
    public Guid? OwnerId { get; private set; }
    public DateTime ChangedAtUtc { get; private set; }

    private DistrictOwnershipChange() { }

    internal DistrictOwnershipChange(int order, Guid? ownerId, DateTime changedAtUtc)
    {
        Order = order;
        OwnerId = ownerId;
        ChangedAtUtc = changedAtUtc;
    }
}
