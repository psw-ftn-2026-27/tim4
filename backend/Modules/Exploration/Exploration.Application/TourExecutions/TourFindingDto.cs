namespace Exploration.Application.TourExecutions;

// One tour in the overview of found details; ExecutionId is the session counted for the tour.
public sealed record TourFindingDto(
    Guid TourId,
    string TourName,
    Guid ExecutionId,
    int FoundCount,
    int DetailCount,
    int FoundPercent);
