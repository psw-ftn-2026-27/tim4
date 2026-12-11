using Games.Application.Badges;
using Games.Domain.Badges;

namespace Games.Infrastructure.Persistence.Badges;

internal sealed class BadgeRepository : IBadgeRepository
{
    private readonly GamesDbContext _context;

    public BadgeRepository(GamesDbContext context)
    {
        _context = context;
    }

    public void AddRange(IEnumerable<Badge> badges)
    {
        _context.Badges.AddRange(badges);
    }
}
