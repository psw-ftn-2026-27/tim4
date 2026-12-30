using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecutions;

// A key point the plan of the session dropped, so the tourist did not hear its part of the story.
public sealed record LeftOutKeyPointDto(Guid Id, string Name, UnavailabilityReason Reason);
