namespace Exploration.Application.TourExecutions;

// A key point of the tour as the review of a session draws it, reached or not. ReachedAt is null when the
// session has not reached it. A key point the plan replaced is drawn at its alternative.
public sealed record PlannedKeyPointDto(Guid Id, string Name, double Latitude, double Longitude, DateTime? ReachedAt);
