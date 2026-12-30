using Exploration.Domain.Tours;

namespace Exploration.Domain.TourExecutions;

// What a new session starts with: where the tourist is, the plan they confirmed, and the places they left out
// of it. A continued session keeps its own, so the plan is null for it.
public sealed record SessionStart(Location Location, TourPlan? Plan, IReadOnlyCollection<Guid> ClosedPlaceIds);
