using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// What the plan of a session does with one key point of the tour. The key point and the alternative
// belong to the tour, so the session refers to them by ID only. The alternative is set only for a replaced
// key point, and the reason is null for a kept one. The arrival is in the tourist's local time: the
// planned one, or the real one once the plan was changed after the place was reached.
public sealed record ExecutionStop
{
    public Guid KeyPointId { get; private init; }
    public Guid? AlternativeId { get; private init; }
    public PlannedStopOutcome Outcome { get; private init; }
    public UnavailabilityReason? Reason { get; private init; }
    public DateTime Arrival { get; private init; }

    public bool IsVisited => Outcome != PlannedStopOutcome.Dropped;

    // The place the tourist goes to: the alternative for a replaced key point.
    public Guid PlaceId => AlternativeId ?? KeyPointId;

    private ExecutionStop() { }

    public ExecutionStop(Guid keyPointId, Guid? alternativeId, PlannedStopOutcome outcome, UnavailabilityReason? reason,
        DateTime arrival)
    {
        KeyPointId = keyPointId;
        AlternativeId = alternativeId;
        Outcome = outcome;
        Reason = reason;
        Arrival = arrival;
    }

    public static ExecutionStop Of(PlannedStop stop) =>
        new(stop.KeyPoint.Id, stop.Alternative?.Id, stop.Outcome, stop.Reason, stop.Arrival);
}
