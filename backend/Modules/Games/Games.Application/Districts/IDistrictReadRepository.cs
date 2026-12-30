using Games.Application.DistrictBrowsing;

namespace Games.Application.Districts;

public interface IDistrictReadRepository
{
    Task<List<DistrictMapItemDto>> GetMapAsync(DateTime? beforeUtc);
    Task<List<Guid>> GetAssignedChallengeIdsAsync();
    Task<DateTime?> GetFirstOwnershipChangeAsync();
}
