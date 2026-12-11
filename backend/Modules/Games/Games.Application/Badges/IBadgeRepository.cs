using Games.Domain.Badges;

namespace Games.Application.Badges;

public interface IBadgeRepository
{
    void AddRange(IEnumerable<Badge> badges);
}
