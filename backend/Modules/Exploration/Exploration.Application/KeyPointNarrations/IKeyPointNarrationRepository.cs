using Exploration.Domain.KeyPointNarrations;

namespace Exploration.Application.KeyPointNarrations;

public interface IKeyPointNarrationRepository
{
    // Null when the key point has no story yet.
    Task<KeyPointNarration?> GetByKeyPointAsync(Guid keyPointId);
    Task<List<KeyPointNarration>> GetByTourAsync(Guid tourId);
    void Add(KeyPointNarration narration);
}
