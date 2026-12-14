using Exploration.Application.NarrationAuthoring;

namespace Exploration.Application.KeyPointNarrations;

public interface IKeyPointNarrationReadRepository
{
    // Null when the tour does not exist or belongs to another author. Key points without a story
    // are left out.
    Task<List<KeyPointNarrationDto>?> GetByAuthoredTourAsync(Guid tourId, Guid authorId);
}
