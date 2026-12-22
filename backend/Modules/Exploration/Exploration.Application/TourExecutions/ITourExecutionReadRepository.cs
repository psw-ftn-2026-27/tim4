namespace Exploration.Application.TourExecutions;

public interface ITourExecutionReadRepository
{
    // Null when the tour does not exist. Holds every key point, in tour order, with its details in their order.
    Task<ExecutedTourDto?> GetExecutedTourAsync(Guid tourId);
    // The tour of the tourist's session in progress; null when the tourist has no tour in progress.
    Task<Guid?> GetInProgressTourIdAsync(Guid touristId);
    // For each tour the tourist has completed, the ID of the last completed session of it.
    Task<Dictionary<Guid, Guid>> GetLastCompletedExecutionIdsAsync(Guid touristId);
    // True when the tourist has a session of the tour in any status: in progress, completed or abandoned.
    Task<bool> HasStartedTourAsync(Guid touristId, Guid tourId);
}
