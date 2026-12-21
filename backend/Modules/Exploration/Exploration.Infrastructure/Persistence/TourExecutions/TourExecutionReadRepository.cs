using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal sealed class TourExecutionReadRepository : ITourExecutionReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourExecutionReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ExecutedTourDto?> GetExecutedTourAsync(Guid tourId)
    {
        // The details are read as the whole JSON array of each key point and mapped here, after loading,
        // because a detail's number is its place in that array. Reading owned JSON entities without their
        // tour requires a query without tracking.
        var tour = await _dbContext.Tours
            .AsNoTracking()
            .Where(tour => tour.Id == tourId)
            .Select(tour => new
            {
                tour.Id,
                tour.Name,
                KeyPoints = tour.KeyPoints
                    .Select(keyPoint => new
                    {
                        keyPoint.Id,
                        keyPoint.Name,
                        keyPoint.Location.Latitude,
                        keyPoint.Location.Longitude,
                        keyPoint.Secret,
                        keyPoint.ImageAddress,
                        keyPoint.Details,
                        // Games fills in the name and availability in the queries class.
                        Challenge = keyPoint.Challenge == null
                            ? null
                            : new KeyPointChallengeDto(keyPoint.Challenge.Kind, keyPoint.Challenge.ChallengeId, null, false)
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync();

        if (tour is null)
        {
            return null;
        }

        return new ExecutedTourDto(
            tour.Id,
            tour.Name,
            tour.KeyPoints
                .Select(keyPoint => new ExecutedKeyPointDto(
                    keyPoint.Id,
                    keyPoint.Name,
                    keyPoint.Latitude,
                    keyPoint.Longitude,
                    keyPoint.Secret,
                    keyPoint.ImageAddress,
                    // Null for a key point stored before details existed.
                    (keyPoint.Details ?? [])
                        .Select(detail => new ExecutedDetailDto(
                            detail.Id,
                            detail.Name,
                            detail.Story,
                            detail.Frame.Left,
                            detail.Frame.Top,
                            detail.Frame.Width,
                            detail.Frame.Height))
                        .ToList(),
                    keyPoint.Challenge))
                .ToList());
    }

    // The last completed session is the one completed most recently.
    public async Task<Dictionary<Guid, Guid>> GetLastCompletedExecutionIdsAsync(Guid touristId)
    {
        var completed = await _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId && execution.Status == TourExecutionStatus.Completed)
            .Select(execution => new { execution.TourId, execution.Id, execution.CompletedAt })
            .ToListAsync();

        return completed
            .GroupBy(execution => execution.TourId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(execution => execution.CompletedAt).First().Id);
    }

    public Task<bool> HasStartedTourAsync(Guid touristId, Guid tourId)
    {
        return _dbContext.TourExecutions
            .AnyAsync(execution => execution.TouristId == touristId && execution.TourId == tourId);
    }

    public Task<Guid?> GetInProgressTourIdAsync(Guid touristId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId && execution.Status == TourExecutionStatus.InProgress)
            .Select(execution => (Guid?)execution.TourId)
            .FirstOrDefaultAsync();
    }
}
