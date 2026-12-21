using Exploration.Application.KeyPointNarrations;
using Exploration.Domain.KeyPointNarrations;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.KeyPointNarrations;

internal sealed class KeyPointNarrationRepository : IKeyPointNarrationRepository
{
    private readonly ExplorationDbContext _dbContext;

    public KeyPointNarrationRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<KeyPointNarration?> GetByKeyPointAsync(Guid keyPointId)
    {
        return _dbContext.KeyPointNarrations.FirstOrDefaultAsync(narration => narration.KeyPointId == keyPointId);
    }

    public Task<List<KeyPointNarration>> GetByTourAsync(Guid tourId)
    {
        return _dbContext.KeyPointNarrations.Where(narration => narration.TourId == tourId).ToListAsync();
    }

    public void Add(KeyPointNarration narration)
    {
        _dbContext.KeyPointNarrations.Add(narration);
    }
}
