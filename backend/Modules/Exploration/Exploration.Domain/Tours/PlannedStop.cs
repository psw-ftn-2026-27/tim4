namespace Exploration.Domain.Tours;

// What the plan does with one key point of the tour. The arrival is at the place really visited; for a
// dropped key point it is the arrival at which the key point was found unavailable. The key point arrival
// is always at the key point itself, so for a replaced one it is the moment the reason holds for. The
// alternative is set only for a replaced key point. The reason is the one of the key point, and null for a kept one.
public sealed record PlannedStop(
    KeyPoint KeyPoint,
    DateTime Arrival,
    DateTime KeyPointArrival,
    PlannedStopOutcome Outcome,
    AlternativeKeyPoint? Alternative,
    UnavailabilityReason? Reason)
{
    public bool IsVisited => Outcome != PlannedStopOutcome.Dropped;

    // The ID of the key point or the alternative really visited, so null for a dropped key point.
    public Guid? VisitedPlaceId => IsVisited ? Alternative?.Id ?? KeyPoint.Id : null;

    // The place really visited, so null for a dropped key point.
    public Location? VisitedLocation => IsVisited ? Alternative?.Location ?? KeyPoint.Location : null;
}
