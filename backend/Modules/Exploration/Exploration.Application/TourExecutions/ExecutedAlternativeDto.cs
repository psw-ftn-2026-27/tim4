namespace Exploration.Application.TourExecutions;

// An alternative as the queries read it. It takes the place of its key point when the plan replaces it.
public sealed record ExecutedAlternativeDto(Guid Id, string Name, double Latitude, double Longitude, string Story);
