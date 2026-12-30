using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecutions;

// What the plan does with one key point. AlternativeName is set only for a replaced key point, and Reason
// is null for a kept one. Arrival is the tourist's local time, without an offset.
public sealed record ActiveStopDto(
    Guid KeyPointId,
    string KeyPointName,
    bool IsSecondary,
    PlannedStopOutcome Outcome,
    UnavailabilityReason? Reason,
    string? AlternativeName,
    DateTime Arrival,
    bool IsReached);
