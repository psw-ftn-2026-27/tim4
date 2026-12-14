using Exploration.Application.KeyPointNarrations;
using Exploration.Application.NarrationAuthoring;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.KeyPointNarrations;

internal sealed class KeyPointNarrationReadRepository : IKeyPointNarrationReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public KeyPointNarrationReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<KeyPointNarrationDto>?> GetByAuthoredTourAsync(Guid tourId, Guid authorId)
    {
        var isAuthored = await _dbContext.Tours.AnyAsync(tour => tour.Id == tourId && tour.AuthorId == authorId);
        if (!isAuthored)
        {
            return null;
        }

        return await _dbContext.KeyPointNarrations
            .Where(narration => narration.TourId == tourId)
            .Select(narration => new KeyPointNarrationDto(
                narration.Id,
                narration.KeyPointId,
                narration.ActiveTakeId,
                narration.Takes
                    .Select(take => new NarrationTakeDto(
                        take.Id,
                        take.Source,
                        take.Audio.Address,
                        take.Audio.DurationInSeconds,
                        take.Trim == null ? null : take.Trim.StartInSeconds,
                        take.Trim == null ? null : take.Trim.EndInSeconds,
                        take.Transcript.Text,
                        take.Voice == null ? null : take.Voice.Voice,
                        take.Voice == null ? null : take.Voice.Speed,
                        take.CreatedAt))
                    .ToList()))
            .ToListAsync();
    }
}
