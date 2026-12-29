using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourPlanning;

// KeyPointArrival is the arrival at the key point itself, even when an alternative replaces it.
// Location is the place really visited: the alternative's for a replaced key point, null for a dropped one.
public sealed record PlannedStopDto(
    Guid KeyPointId,
    string KeyPointName,
    bool IsSecondary,
    DateTime Arrival,
    DateTime KeyPointArrival,
    PlannedStopOutcome Outcome,
    UnavailabilityReason? Reason,
    string? AlternativeName,
    LocationDto? Location);
