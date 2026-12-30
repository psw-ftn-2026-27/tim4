namespace Exploration.Domain.TourExecutions;

// A change of the plan the tourist declined. The cause is kept, so that a declined report of another
// tourist does not hide a later change by the author.
public sealed record DeclinedChange
{
    public Guid PlaceId { get; private init; }
    public PlanChangeCause Cause { get; private init; }
    public DateTimeOffset DeclinedAt { get; private init; }

    private DeclinedChange() { }

    public DeclinedChange(Guid placeId, PlanChangeCause cause, DateTimeOffset declinedAt)
    {
        PlaceId = placeId;
        Cause = cause;
        DeclinedAt = declinedAt;
    }
}
