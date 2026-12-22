using Exploration.Application.TourExecutions;
using Exploration.Domain.TourExecutions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal sealed class TourExecutionRepository : ITourExecutionRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourExecutionRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourExecution?> GetInProgressByTouristAsync(Guid touristId)
    {
        return _dbContext.TourExecutions.FirstOrDefaultAsync(execution =>
            execution.TouristId == touristId && execution.Status == TourExecutionStatus.InProgress);
    }

    public Task<TourExecution?> GetByTouristAsync(Guid touristId, Guid executionId)
    {
        return _dbContext.TourExecutions.FirstOrDefaultAsync(execution =>
            execution.Id == executionId && execution.TouristId == touristId);
    }

    public Task<List<TourExecution>> GetByTourAsync(Guid tourId)
    {
        return _dbContext.TourExecutions.Where(execution => execution.TourId == tourId).ToListAsync();
    }

    public Task<List<TourExecution>> GetAllByTouristAsync(Guid touristId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId)
            .ToListAsync();
    }

    public Task<List<TourExecution>> GetAllByTourAsync(Guid tourId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TourId == tourId)
            .ToListAsync();
    }

    public void Add(TourExecution execution)
    {
        _dbContext.TourExecutions.Add(execution);
    }
}
