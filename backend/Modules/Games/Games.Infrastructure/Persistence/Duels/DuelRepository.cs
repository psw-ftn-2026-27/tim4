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
        return _context.Duels.SingleOrDefaultAsync(duel => duel.Id == id);
    }

    // An open duel has not expired while it was opened at most Duel.JoinPeriodInMinutes ago (see Duel.IsExpired).
    public Task<Duel?> GetOpenByCodeAsync(DuelCode code, DateTime now)
    {
        var openedAfter = now.AddMinutes(-Duel.JoinPeriodInMinutes);
        return _context.Duels.FirstOrDefaultAsync(duel =>
            duel.Code == code && duel.Status == DuelStatus.Open && duel.OpenedAt >= openedAfter);
    }

    public Task<List<Duel>> GetOpenOrInProgressByPlayerAsync(Guid playerId)
    {
        return _context.Duels
            .Where(duel => (duel.CreatorId == playerId || duel.OpponentId == playerId)
                && (duel.Status == DuelStatus.Open || duel.Status == DuelStatus.InProgress))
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
}
