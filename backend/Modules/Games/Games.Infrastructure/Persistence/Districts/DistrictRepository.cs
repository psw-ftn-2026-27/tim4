using Games.Application.Districts;
using Games.Domain.Districts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Districts;

internal sealed class DistrictRepository : IDistrictRepository
{
    private readonly GamesDbContext _context;

    public DistrictRepository(GamesDbContext context)
    {
        _context = context;
    }

    public void Add(District district)
    {
        _context.Districts.Add(district);
    }

    public Task<District?> GetByChallengeIdAsync(Guid challengeId)
    {
        return _context.Districts.AsSplitQuery()
            .SingleOrDefaultAsync(district => district.Challenges.Any(item => item.ChallengeId == challengeId));
    }

    public Task<District?> GetByIdAsync(Guid id) =>
        _context.Districts.AsSplitQuery().SingleOrDefaultAsync(district => district.Id == id);

    public Task<List<District>> GetOwnedByAsync(Guid playerId) =>
        _context.Districts.AsSplitQuery().Where(district => district.OwnerId == playerId).ToListAsync();

    public Task<List<District>> GetDueForDefenseAsync(DateTime nowUtc) =>
        _context.Districts.AsSplitQuery()
            .Where(district => district.OwnerId != null &&
                (district.DefenseDueAtUtc == null || district.DefenseDueAtUtc <= nowUtc)).ToListAsync();
}
