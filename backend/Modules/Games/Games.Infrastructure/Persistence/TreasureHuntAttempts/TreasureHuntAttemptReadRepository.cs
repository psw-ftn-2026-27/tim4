using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHuntPlaying;
using Games.Domain.TreasureHuntAttempts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.TreasureHuntAttempts;

internal sealed class TreasureHuntAttemptReadRepository : ITreasureHuntAttemptReadRepository
{
    private readonly GamesDbContext _context;

    public TreasureHuntAttemptReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    // Only completed attempts: an abandoned one never enters the leaderboard (P5). Shortest duration first; with equal durations, the earlier completion goes first.
    public async Task<PageResult<LeaderboardEntryDto>> GetLeaderboardAsync(Guid huntId, int page, int pageSize)
    {
        var completed = _context.TreasureHuntAttempts.AsNoTracking()
            .Where(attempt => attempt.HuntId == huntId && attempt.Status == TreasureHuntAttemptStatus.Completed);
        var totalCount = await completed.CountAsync();
        var items = await completed
            .OrderBy(attempt => attempt.CompletedAt!.Value - attempt.StartedAt)
            .ThenBy(attempt => attempt.CompletedAt)
            .ThenBy(attempt => attempt.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(attempt => new LeaderboardEntryDto(
                attempt.UserId, null, attempt.CompletedAt!.Value - attempt.StartedAt, attempt.CompletedAt.Value))
            .ToListAsync();
        return new PageResult<LeaderboardEntryDto>(items, totalCount);
    }
}
