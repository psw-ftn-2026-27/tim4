using Exploration.Application.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.AlternativeAuthoring;

public sealed class AlternativeAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;

    public AlternativeAuthoringQueries(ITourReadRepository tourReadRepository)
    {
        _tourReadRepository = tourReadRepository;
    }

    public async Task<List<AlternativeDto>> GetByKeyPointAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        return await _tourReadRepository.GetAlternativesOfAuthoredTourAsync(tourId, keyPointId, authorId)
            ?? throw new NotFoundException($"Key point {keyPointId} of tour {tourId} does not exist.");
    }
}
