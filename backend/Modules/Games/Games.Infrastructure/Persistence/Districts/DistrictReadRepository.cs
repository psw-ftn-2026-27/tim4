using Games.Application.DistrictAuthoring;
using Games.Application.DistrictBrowsing;
using Games.Application.Districts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Districts;

internal sealed class DistrictReadRepository : IDistrictReadRepository
{
    private readonly GamesDbContext _context;

    public DistrictReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<List<DistrictMapItemDto>> GetMapAsync(DateTime? beforeUtc) =>
        _context.Districts.AsNoTracking().OrderBy(item => item.Name).ThenBy(item => item.Id)
            .Select(item => new DistrictMapItemDto(item.Id, item.Name,
                item.Boundary.OrderBy(point => point.Order)
                    .Select(point => new DistrictPointDto(point.Latitude, point.Longitude)).ToList(),
                beforeUtc == null ? item.OwnerId : item.OwnershipChanges
                    .Where(change => change.ChangedAtUtc < beforeUtc)
                    .OrderByDescending(change => change.Order)
                    .Select(change => change.OwnerId).FirstOrDefault(),
                item.DefenseDueAtUtc, "unowned", null))
            .ToListAsync();

    public Task<List<Guid>> GetAssignedChallengeIdsAsync() =>
        _context.Districts.SelectMany(item => item.Challenges).Select(item => item.ChallengeId).ToListAsync();

    public Task<DateTime?> GetFirstOwnershipChangeAsync() =>
        _context.Districts.SelectMany(item => item.OwnershipChanges).MinAsync(change => (DateTime?)change.ChangedAtUtc);
}
