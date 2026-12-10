using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionRepository
{
    // Null when the tourist has no tour in progress.
    Task<TourExecution?> GetInProgressByTouristAsync(Guid touristId);
    // Null when the session does not exist or belongs to another tourist.
    Task<TourExecution?> GetByTouristAsync(Guid touristId, Guid executionId);
    // Every session of the tourist, in any status.
    Task<List<TourExecution>> GetAllByTouristAsync(Guid touristId);
    void Add(TourExecution execution);
}
