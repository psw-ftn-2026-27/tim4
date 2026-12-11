namespace Exploration.Application.TourExecutions;

public sealed record MostMissedTourDto(Guid TourId, string TourName, Guid ExecutionId, int MissedCount);
