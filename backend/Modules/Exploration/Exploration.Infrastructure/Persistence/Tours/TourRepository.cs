using Exploration.Application.Tours;
using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Tours;

internal sealed class TourRepository : ITourRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Tour?> GetByIdAsync(Guid id)
    {
        return _dbContext.Tours.FirstOrDefaultAsync(tour => tour.Id == id);
    }

    public Task<List<Tour>> GetByIdsAsync(List<Guid> ids)
    {
        return _dbContext.Tours.Where(tour => ids.Contains(tour.Id)).ToListAsync();
    }

    public Task<List<Tour>> GetPublishedInAsync(SearchPeriod period)
    {
        return _dbContext.Tours
            .Where(tour => tour.PublishedAt >= period.Start && tour.PublishedAt < period.End)
            .ToListAsync();
    }

    public void Add(Tour tour)
    {
        _dbContext.Tours.Add(tour);
    }
}
