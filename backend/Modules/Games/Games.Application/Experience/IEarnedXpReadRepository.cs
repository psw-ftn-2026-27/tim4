using Games.Application.PlayerExperience;

using Shared.Domain;

namespace Games.Application.Experience;

public interface IEarnedXpReadRepository
{
    Task<TotalXpDto> GetTotalXpAsync(Guid userId);
    Task<PageResult<XpAwardDto>> GetHistoryAsync(Guid userId, int page, int pageSize);
    Task<List<XpAwardDto>> GetChronologicalAwardsAsync(Guid userId);
}
