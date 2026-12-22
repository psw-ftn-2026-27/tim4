using Games.Application.ChallengeAvailability;
using Games.Application.LocationChallengeAuthoring;
using Shared.Domain;

namespace Games.Application.LocationChallenges;

public interface ILocationChallengeReadRepository
{
    Task<PageResult<LocationChallengeDto>> GetPageAsync(Guid userId, bool isAdministrator, int page, int pageSize);
    Task<LocationChallengeDetailsDto?> GetDetailsAsync(Guid id);
    Task<List<ChallengeLocationDto>> GetPublishedLocationsAsync();
    Task<bool> IsPublishedAsync(Guid id);
    Task<(bool IsActive, bool IsCompleted)> GetPlayerProgressAsync(Guid id, Guid playerId);
}
