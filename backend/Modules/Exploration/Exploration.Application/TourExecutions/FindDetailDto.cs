namespace Exploration.Application.TourExecutions;

// The detail the tourist states they found, and the reached key point it belongs to.
public sealed record FindDetailDto(Guid KeyPointId, Guid DetailId);
