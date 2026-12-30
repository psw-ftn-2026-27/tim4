using Games.Application.Duels;
using Games.Domain.Duels;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Duels;

internal sealed class DuelRepository : IDuelRepository
{
    private readonly GamesDbContext _context;

    public DuelRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<Duel?> GetByIdAsync(Guid id)
    {
        return DuelsWithRounds().SingleOrDefaultAsync(duel => duel.Id == id);
    }

    public Task<Duel?> GetForParticipantAsync(Guid duelId, Guid playerId)
    {
        return DuelsWithRounds().SingleOrDefaultAsync(duel =>
            duel.Id == duelId && (duel.CreatorId == playerId || duel.OpponentId == playerId));
    }

    // An open duel has not expired while it was opened at most Duel.JoinPeriodInMinutes ago (see Duel.IsExpired).
    public Task<Duel?> GetOpenByCodeAsync(DuelCode code, DateTime now)
    {
        var openedAfter = now.AddMinutes(-Duel.JoinPeriodInMinutes);
        return DuelsWithRounds().FirstOrDefaultAsync(duel =>
            duel.Code == code && duel.Status == DuelStatus.Open && duel.OpenedAt >= openedAfter);
    }

    public Task<List<Duel>> GetOpenOrInProgressByPlayerAsync(Guid playerId)
    {
        return DuelsWithRounds()
            .Where(duel => (duel.CreatorId == playerId || duel.OpponentId == playerId)
                && (duel.Status == DuelStatus.Open || duel.Status == DuelStatus.InProgress))
            .ToListAsync();
    }

    public Task<List<Duel>> GetByParticipantAsync(Guid playerId)
    {
        return DuelsWithRounds()
            .Where(duel => duel.CreatorId == playerId || duel.OpponentId == playerId)
            .ToListAsync();
    }

    public Task<List<Duel>> GetBetweenAsync(Guid playerId, Guid opponentId)
    {
        return DuelsWithRounds()
            .Where(duel => (duel.CreatorId == playerId && duel.OpponentId == opponentId)
                || (duel.CreatorId == opponentId && duel.OpponentId == playerId))
            .ToListAsync();
    }

    public Task<List<DuelCode>> GetCodesOfOpenDuelsAsync(DateTime now)
    {
        var openedAfter = now.AddMinutes(-Duel.JoinPeriodInMinutes);
        return _context.Duels.AsNoTracking()
            .Where(duel => duel.Status == DuelStatus.Open && duel.OpenedAt >= openedAfter)
            .Select(duel => duel.Code)
            .ToListAsync();
    }

    public void Add(Duel duel)
    {
        _context.Duels.Add(duel);
    }

    // The rounds are a separate table; their questions and answers are owned by them and come along.
    private IQueryable<Duel> DuelsWithRounds()
    {
        return _context.Duels.Include(duel => duel.Rounds);
    }
}
