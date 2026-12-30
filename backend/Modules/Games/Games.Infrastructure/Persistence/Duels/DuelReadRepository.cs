using Games.Application.DuelPlaying;
using Games.Application.Duels;
using Games.Domain.Duels;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Duels;

internal sealed class DuelReadRepository : IDuelReadRepository
{
    private readonly GamesDbContext _context;

    public DuelReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    // An open duel opened more than Duel.JoinPeriodInMinutes ago is shown as expired (see Duel.IsExpired).
    // The emails are left null here; DuelPlayingQueries fills them from the Identity module.
    public Task<DuelDto?> GetForParticipantAsync(Guid duelId, Guid playerId, DateTime now)
    {
        var openedAfter = now.AddMinutes(-Duel.JoinPeriodInMinutes);
        return _context.Duels.AsNoTracking()
            .Where(duel => duel.Id == duelId && (duel.CreatorId == playerId || duel.OpponentId == playerId))
            .Join(_context.Quizzes, duel => duel.QuizId, quiz => quiz.Id,
                (duel, quiz) => new { Duel = duel, QuizName = quiz.Name })
            .Select(item => new DuelDto(
                item.Duel.Id,
                item.Duel.Code.Value,
                item.Duel.Status == DuelStatus.InProgress ? DuelState.InProgress
                    : item.Duel.Status == DuelStatus.Cancelled ? DuelState.Cancelled
                    : item.Duel.OpenedAt < openedAfter ? DuelState.Expired
                    : DuelState.Open,
                item.QuizName,
                item.Duel.CreatorId,
                null,
                item.Duel.OpponentId,
                null))
            .SingleOrDefaultAsync();
    }
}
