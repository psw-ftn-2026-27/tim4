using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.AvailabilityAuthoring;

public sealed class AvailabilityAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AvailabilityAuthoringService(ITourRepository tourRepository, IUnitOfWork unitOfWork)
    {
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task ChangeAvailabilityAsync(Guid tourId, Guid keyPointId, Guid authorId, AvailabilityDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.ChangeAvailability(keyPointId, CreateAvailability(dto));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeAlternativeAvailabilityAsync(Guid tourId, Guid keyPointId, Guid alternativeId, Guid authorId, AvailabilityDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.ChangeAlternativeAvailability(keyPointId, alternativeId, CreateAvailability(dto));
        await _unitOfWork.SaveChangesAsync();
    }

    // The place is a key point or an alternative.
    public async Task CloseTemporarilyAsync(Guid tourId, Guid placeId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.CloseTemporarily(placeId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MarkAsSecondaryAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.MarkAsSecondary(keyPointId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MarkAsEssentialAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.MarkAsEssential(keyPointId);
        await _unitOfWork.SaveChangesAsync();
    }

    private static Availability CreateAvailability(AvailabilityDto dto) =>
        new(
            dto.Seasons.Select(season => new Season(season.StartMonth, season.StartDay, season.EndMonth, season.EndDay)).ToList(),
            dto.OpeningHours.Select(hours => new OpeningHours(hours.Day, hours.Start, hours.End)).ToList(),
            dto.IsTemporarilyClosed);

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
