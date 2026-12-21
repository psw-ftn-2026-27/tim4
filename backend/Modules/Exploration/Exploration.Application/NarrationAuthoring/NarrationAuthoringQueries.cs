using Exploration.Application.KeyPointNarrations;
using Shared.Domain.Exceptions;

namespace Exploration.Application.NarrationAuthoring;

public sealed class NarrationAuthoringQueries
{
    private readonly IKeyPointNarrationReadRepository _narrationReadRepository;

    public NarrationAuthoringQueries(IKeyPointNarrationReadRepository narrationReadRepository)
    {
        _narrationReadRepository = narrationReadRepository;
    }

    public async Task<List<KeyPointNarrationDto>> GetByTourAsync(Guid tourId, Guid authorId)
    {
        return await _narrationReadRepository.GetByAuthoredTourAsync(tourId, authorId)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
    }
}
