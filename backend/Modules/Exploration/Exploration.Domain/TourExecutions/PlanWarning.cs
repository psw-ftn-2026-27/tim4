using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// A place left in the plan of a session that the tourist may find closed. ReportedAt is set only for a
// report of another tourist.
public sealed record PlanWarning(
    Guid KeyPointId,
    Guid PlaceId,
    PlanChangeCause Cause,
    UnavailabilityReason Reason,
    DateTimeOffset? ReportedAt);
