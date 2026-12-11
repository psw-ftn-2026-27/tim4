using Games.Application.TreasureHuntAttempts;
using Games.Domain.TreasureHuntAttempts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TreasureHuntAttempts;

internal sealed class TreasureHuntAttemptRepository : ITreasureHuntAttemptRepository
{
    private readonly GamesDbContext _context;

    public TreasureHuntAttemptRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<TreasureHuntAttempt?> GetByIdAsync(Guid id)
    {
        return _context.TreasureHuntAttempts.SingleOrDefaultAsync(attempt => attempt.Id == id);
    }

    public Task<List<TreasureHuntAttempt>> GetByHuntAndUserAsync(Guid huntId, Guid userId)
    {
        return _context.TreasureHuntAttempts
            .Where(attempt => attempt.HuntId == huntId && attempt.UserId == userId)
            .ToListAsync();
    }

    public Task<TreasureHuntAttempt?> GetInProgressAsync(Guid huntId, Guid userId)
    {
        return _context.TreasureHuntAttempts.SingleOrDefaultAsync(attempt =>
            attempt.HuntId == huntId && attempt.UserId == userId
            && attempt.Status == TreasureHuntAttemptStatus.InProgress);
    }

    public Task<List<TreasureHuntAttempt>> GetInProgressByHuntAsync(Guid huntId)
    {
        return _context.TreasureHuntAttempts
            .Where(attempt => attempt.HuntId == huntId && attempt.Status == TreasureHuntAttemptStatus.InProgress)
            .ToListAsync();
    }

    public void Add(TreasureHuntAttempt attempt)
    {
        _context.TreasureHuntAttempts.Add(attempt);
    }
}
