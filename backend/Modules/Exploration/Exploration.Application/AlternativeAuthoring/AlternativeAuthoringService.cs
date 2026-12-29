using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.AlternativeAuthoring;

public sealed class AlternativeAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AlternativeAuthoringService(ITourRepository tourRepository, IUnitOfWork unitOfWork)
    {
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task AddAsync(Guid tourId, Guid keyPointId, Guid authorId, SaveAlternativeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.AddAlternative(keyPointId, dto.Name, new Location(dto.Latitude, dto.Longitude), dto.Story);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeAsync(Guid tourId, Guid keyPointId, Guid alternativeId, Guid authorId, SaveAlternativeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.ChangeAlternative(keyPointId, alternativeId, dto.Name, new Location(dto.Latitude, dto.Longitude), dto.Story);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MoveAsync(Guid tourId, Guid keyPointId, Guid alternativeId, Guid authorId, MoveAlternativeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.MoveAlternative(keyPointId, alternativeId, dto.Position);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveAsync(Guid tourId, Guid keyPointId, Guid alternativeId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.RemoveAlternative(keyPointId, alternativeId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
