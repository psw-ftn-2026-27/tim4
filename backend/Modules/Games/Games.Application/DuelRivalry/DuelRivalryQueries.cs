using Games.Application.Duels;
using Games.Application.Quizzes;
using Games.Domain.Duels;
using Identity.Contracts;

namespace Games.Application.DuelRivalry;

// The score is derived from the duels, not stored, so the duels are loaded as aggregates and nothing is saved.
// Only duels in which the explorer took part are loaded, so an explorer sees no score they are not part of (P5).
public sealed class DuelRivalryQueries
{
    private readonly IDuelRepository _duels;
    private readonly IQuizRepository _quizzes;
    private readonly RivalryCalculator _calculator;
    private readonly IIdentityApi _identityApi;

    public DuelRivalryQueries(IDuelRepository duels, IQuizRepository quizzes, RivalryCalculator calculator,
        IIdentityApi identityApi)
    {
        _duels = duels;
        _quizzes = quizzes;
        _calculator = calculator;
        _identityApi = identityApi;
    }

    // Sorted by email, like the explorers of the Identity module; an opponent without an email comes last.
    public async Task<List<RivalDto>> GetRivalsAsync(Guid playerId)
    {
        var duels = await _duels.GetByParticipantAsync(playerId);
        var rivals = _calculator.RivalsOf(playerId, duels, DateTime.UtcNow);
        var emails = await EmailsOfAsync(rivals.Select(rival => rival.OpponentId).ToList());
        return rivals
            .Select(rival => new RivalDto(rival.OpponentId, emails.GetValueOrDefault(rival.OpponentId), rival.Wins,
                rival.Losses, rival.Draws))
            .OrderBy(rival => rival.OpponentEmail is null)
            .ThenBy(rival => rival.OpponentEmail)
            .ToList();
    }

    public async Task<RivalryDto> GetRivalryAsync(Guid playerId, Guid opponentId)
    {
        var duels = await _duels.GetBetweenAsync(playerId, opponentId);
        var rivalry = _calculator.Calculate(playerId, opponentId, duels, DateTime.UtcNow);
        var emails = await EmailsOfAsync([opponentId]);
        var quizIds = rivalry.RecentDuels.Select(duel => duel.QuizId).Distinct().ToList();
        var quizNames = (await _quizzes.GetByIdsAsync(quizIds)).ToDictionary(quiz => quiz.Id, quiz => quiz.Name);
        return new RivalryDto(
            opponentId,
            emails.GetValueOrDefault(opponentId),
            ScoreDtoOf(rivalry.Player),
            ScoreDtoOf(rivalry.Opponent),
            rivalry.RecentDuels.Select(duel => DuelDtoOf(duel, quizNames)).ToList());
    }

    private async Task<Dictionary<Guid, string>> EmailsOfAsync(List<Guid> userIds)
    {
        var explorers = await _identityApi.GetExplorersByIdsAsync(userIds);
        return explorers.ToDictionary(explorer => explorer.Id, explorer => explorer.Email);
    }

    private static RivalryScoreDto ScoreDtoOf(RivalryScore score)
    {
        return new RivalryScoreDto(score.Wins, score.Losses, score.Draws, score.CorrectAnswerPercentage,
            score.AverageAnswerTime?.TotalSeconds, score.LongestStreak);
    }

    private static RivalryDuelDto DuelDtoOf(RivalryDuel duel, Dictionary<Guid, string> quizNames)
    {
        return new RivalryDuelDto(duel.DuelId, duel.PlayedAt, quizNames.GetValueOrDefault(duel.QuizId), duel.Result,
            duel.RoundStrip
                .Select(round => new RivalryRoundDto(round.WonBy, round.WinnerAnswerTime?.TotalSeconds))
                .ToList());
    }
}
