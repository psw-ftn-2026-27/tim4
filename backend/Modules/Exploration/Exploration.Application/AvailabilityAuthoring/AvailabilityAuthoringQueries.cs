using Exploration.Application.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.AvailabilityAuthoring;

public sealed class AvailabilityAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;

    public AvailabilityAuthoringQueries(ITourReadRepository tourReadRepository)
    {
        _tourReadRepository = tourReadRepository;
    }

    public async Task<List<KeyPointAvailabilityDto>> GetByTourAsync(Guid tourId, Guid authorId)
    {
        return await _tourReadRepository.GetAvailabilityOfAuthoredTourAsync(tourId, authorId)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
    }
}
