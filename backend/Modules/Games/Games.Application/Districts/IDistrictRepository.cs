using Games.Domain.Districts;

namespace Games.Application.Districts;

public interface IDistrictRepository
{
    void Add(District district);
    Task<District?> GetByChallengeIdAsync(Guid challengeId);
    Task<District?> GetByIdAsync(Guid id);
    Task<List<District>> GetOwnedByAsync(Guid playerId);
    Task<List<District>> GetDueForDefenseAsync(DateTime nowUtc);
}
