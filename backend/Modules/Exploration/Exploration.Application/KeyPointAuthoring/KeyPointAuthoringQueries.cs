using Exploration.Application.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.KeyPointAuthoring;

public sealed class KeyPointAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;

    public KeyPointAuthoringQueries(ITourReadRepository tourReadRepository)
    {
        _tourReadRepository = tourReadRepository;
    }

    public async Task<List<KeyPointDto>> GetByTourAsync(Guid tourId, Guid authorId)
    {
        return await _tourReadRepository.GetKeyPointsOfAuthoredTourAsync(tourId, authorId)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
    }

    public async Task<KeyPointWithDetailsDto> GetDetailsAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        return await _tourReadRepository.GetKeyPointDetailsOfAuthoredTourAsync(tourId, keyPointId, authorId)
            ?? throw new NotFoundException($"Key point {keyPointId} of tour {tourId} does not exist.");
    }
}
