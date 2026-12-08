using Games.Application.ChallengeAvailability;
using Games.Domain.LocationChallenges;
using Games.Application.LocationChallengeAuthoring;
using Games.Application.LocationChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.LocationChallenges;

internal sealed class LocationChallengeReadRepository : ILocationChallengeReadRepository
{
    private readonly GamesDbContext _context;

    public LocationChallengeReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    public async Task<PageResult<LocationChallengeDto>> GetPageAsync(Guid userId, bool isAdministrator, int page, int pageSize)
    {
        var challenges = _context.LocationChallenges.AsNoTracking();
        if (!isAdministrator)
        {
            challenges = challenges.Where(challenge => challenge.Status == LocationChallengeStatus.Published ||
                _context.LocationChallengeAttempts.Any(attempt =>
                    attempt.ChallengeId == challenge.Id && attempt.UserId == userId));
        }

        var total = await challenges.CountAsync();
        var items = await challenges.OrderBy(challenge => challenge.Name).ThenBy(challenge => challenge.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(challenge => new LocationChallengeDto(challenge.Id, challenge.Name,
                challenge.StartLatitude, challenge.StartLongitude, challenge.XpReward, challenge.HiddenLocations.Count,
                _context.LocationChallengeAttempts.Any(attempt =>
                    attempt.ChallengeId == challenge.Id && attempt.UserId == userId && attempt.CompletedAt == null),
                _context.LocationChallengeAttempts
                    .Where(attempt => attempt.ChallengeId == challenge.Id &&
                        attempt.UserId == userId && attempt.CompletedAt != null)
                    .Select(attempt => (int?)attempt.AwardedXp)
                    .FirstOrDefault(), challenge.Status.ToString()))
            .ToListAsync();

        return new PageResult<LocationChallengeDto>(items, total);
    }

    public Task<LocationChallengeDetailsDto?> GetDetailsAsync(Guid id)
    {
        return _context.LocationChallenges.AsNoTracking().Where(challenge => challenge.Id == id)
            .Select(challenge => new LocationChallengeDetailsDto(
                new LocationChallengeDto(challenge.Id, challenge.Name, challenge.StartLatitude,
                    challenge.StartLongitude, challenge.XpReward, challenge.HiddenLocations.Count, false, null,
                    challenge.Status.ToString()),
                challenge.HiddenLocations.OrderBy(point => point.PointId).Select(point => new HiddenLocationDto(
                    point.PointId, point.Latitude, point.Longitude, point.ImageAddress)).ToList()))
            .SingleOrDefaultAsync();
    }

    public Task<List<ChallengeLocationDto>> GetPublishedLocationsAsync()
    {
        return _context.LocationChallenges.Where(challenge => challenge.Status == LocationChallengeStatus.Published)
            .Select(challenge => new ChallengeLocationDto(
                challenge.Id, challenge.Name, challenge.StartLatitude, challenge.StartLongitude))
            .ToListAsync();
    }

    public Task<bool> IsPublishedAsync(Guid id)
    {
        return _context.LocationChallenges.AnyAsync(challenge =>
            challenge.Id == id && challenge.Status == LocationChallengeStatus.Published);
    }

    public async Task<(bool IsActive, bool IsCompleted)> GetPlayerProgressAsync(Guid id, Guid playerId)
    {
        var progress = await _context.LocationChallenges.Where(challenge => challenge.Id == id)
            .Select(challenge => new
            {
                IsActive = challenge.Status == LocationChallengeStatus.Published,
                IsCompleted = _context.LocationChallengeAttempts.Any(attempt =>
                    attempt.ChallengeId == challenge.Id && attempt.UserId == playerId && attempt.CompletedAt != null)
            })
            .SingleOrDefaultAsync();

        return (progress?.IsActive ?? false, progress?.IsCompleted ?? false);
    }
}
