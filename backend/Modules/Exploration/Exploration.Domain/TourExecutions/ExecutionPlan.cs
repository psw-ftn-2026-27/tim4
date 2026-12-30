using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// The plan a tourist confirmed for a session: a stop for every key point, in tour order. PlannedAt is the
// moment, in the tourist's local time, from which the unreached stops were planned.
public sealed record ExecutionPlan
{
    private readonly List<ExecutionStop> _stops = [];

    public TransportMode Transport { get; private init; }
    public DateTime PlannedAt { get; private init; }
    public IReadOnlyList<ExecutionStop> Stops => _stops;

    private ExecutionPlan() { }

    public ExecutionPlan(TransportMode transport, DateTime plannedAt, IReadOnlyList<ExecutionStop> stops)
    {
        Transport = transport;
        PlannedAt = plannedAt;
        _stops.AddRange(stops);
    }

    public static ExecutionPlan Of(TourPlan plan) =>
        new(plan.Transport, plan.Departure, plan.Stops.Select(ExecutionStop.Of).ToList());
}
