using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionRepository
{
    // Null when the tourist has no tour in progress.
    Task<TourExecution?> GetInProgressByTouristAsync(Guid touristId);
    // Null when the session does not exist or belongs to another tourist.
    Task<TourExecution?> GetByTouristAsync(Guid touristId, Guid executionId);
    // Every session of the tour, of every tourist and in every status.
    Task<List<TourExecution>> GetByTourAsync(Guid tourId);
    void Add(TourExecution execution);
}
