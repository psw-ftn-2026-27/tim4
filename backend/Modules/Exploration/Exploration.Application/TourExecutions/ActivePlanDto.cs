using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecutions;

// The plan of the session in progress. The rating looks at the whole session, its reached and its remaining
// stops, while the duration is that of the remaining path. The stops are in tour order.
public sealed record ActivePlanDto(StoryRating Rating, int RemainingMinutes, List<ActiveStopDto> Stops);
