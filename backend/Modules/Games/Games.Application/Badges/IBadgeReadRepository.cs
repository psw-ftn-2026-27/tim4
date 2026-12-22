using Games.Application.PlayerExperience;

namespace Games.Application.Badges;

public interface IBadgeReadRepository
{
    Task<List<BadgeDto>> GetByUserAsync(Guid userId);
}
