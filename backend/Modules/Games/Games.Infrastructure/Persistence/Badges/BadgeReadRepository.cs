using Games.Application.Badges;
using Games.Application.PlayerExperience;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Badges;

internal sealed class BadgeReadRepository : IBadgeReadRepository
{
    private readonly GamesDbContext _context;

    public BadgeReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    // Newest first. The name and the image are derived from the stored place through BadgePlace, in the final projection.
    public Task<List<BadgeDto>> GetByUserAsync(Guid userId)
    {
        return _context.Badges.AsNoTracking()
            .Where(badge => badge.UserId == userId)
            .OrderByDescending(badge => badge.AwardedAt)
            .ThenBy(badge => badge.Place)
            .Select(badge => new BadgeDto(badge.Id, badge.Place.Title() + " – " + badge.HuntName,
                badge.Place.ImageUrl(), badge.Place.Value, badge.HuntId, badge.HuntName, badge.AwardedAt))
            .ToListAsync();
    }
}
