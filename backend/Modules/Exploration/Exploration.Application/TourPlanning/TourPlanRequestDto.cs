using Exploration.Domain.Tours;

namespace Exploration.Application.TourPlanning;

// The departure is the tourist's local time with its offset. OmittedPlaceIds are the places other tourists
// reported as closed that the tourist leaves out of the plan.
public sealed record TourPlanRequestDto(DateTimeOffset Departure, TransportMode Transport, List<Guid>? OmittedPlaceIds);
