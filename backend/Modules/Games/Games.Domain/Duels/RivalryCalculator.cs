using Shared.Domain.Exceptions;

namespace Games.Domain.Duels;

// The score is computed over many duels, and no Duel sees the others. Each duel gives its PlayerSummary and
// this service adds them up. Only finished duels count, surrendered ones included; cancelled, expired and
// unfinished ones do not (P1).
public sealed class RivalryCalculator
{
    public const int RecentDuelCount = 10;

    public Rivalry Calculate(Guid playerId, Guid opponentId, IReadOnlyList<Duel> duels, DateTime now)
    {
        var sharedDuels = FinishedDuelsOf(playerId, duels, now)
            .Where(duel => OpponentOf(duel, playerId) == opponentId)
            .OrderByDescending(duel => duel.StartedAt)
            .ToList();
        if (sharedDuels.Count == 0)
        {
            throw new NotFoundException("Sa ovim igračem još niste završili duel.");
        }

        var playerSummaries = sharedDuels.Select(duel => duel.PlayerSummary(playerId, now)).ToList();
        var opponentSummaries = sharedDuels.Select(duel => duel.PlayerSummary(opponentId, now)).ToList();
        var recentDuels = sharedDuels
            .Take(RecentDuelCount)
            .Select((duel, index) => new RivalryDuel(duel.Id, duel.StartedAt.GetValueOrDefault(), duel.QuizId,
                playerSummaries[index].Result, playerSummaries[index].RoundStrip))
            .ToList();
        return new Rivalry(ScoreOf(playerSummaries), ScoreOf(opponentSummaries), recentDuels);
    }

    // Duels against the same opponent add up, whoever of the two opened them.
    public IReadOnlyList<Rival> RivalsOf(Guid playerId, IReadOnlyList<Duel> duels, DateTime now)
    {
        return FinishedDuelsOf(playerId, duels, now)
            .GroupBy(duel => OpponentOf(duel, playerId))
            .Select(group =>
            {
                var results = group.Select(duel => duel.PlayerSummary(playerId, now).Result).ToList();
                return new Rival(group.Key, results.Count(result => result == DuelResult.Win),
                    results.Count(result => result == DuelResult.Loss),
                    results.Count(result => result == DuelResult.Draw));
            })
            .ToList();
    }

    // A cancelled or expired duel never started, and an unfinished one is still being played: none is finished.
    private static IEnumerable<Duel> FinishedDuelsOf(Guid playerId, IEnumerable<Duel> duels, DateTime now)
    {
        return duels.Where(duel => (duel.CreatorId == playerId || duel.OpponentId == playerId)
            && duel.IsFinished(now));
    }

    // A finished duel has been joined, so it has an opponent.
    private static Guid OpponentOf(Duel duel, Guid playerId)
    {
        return duel.CreatorId == playerId ? duel.OpponentId.GetValueOrDefault() : duel.CreatorId;
    }

    private static RivalryScore ScoreOf(List<DuelPlayerSummary> summaries)
    {
        var playedRounds = summaries.Sum(summary => summary.PlayedRounds);
        var answerTimes = summaries.SelectMany(summary => summary.AnswerTimes).ToList();
        return new RivalryScore(
            summaries.Count(summary => summary.Result == DuelResult.Win),
            summaries.Count(summary => summary.Result == DuelResult.Loss),
            summaries.Count(summary => summary.Result == DuelResult.Draw),
            playedRounds == 0 ? null : 100.0 * summaries.Sum(summary => summary.CorrectAnswers) / playedRounds,
            answerTimes.Count == 0 ? null : TimeSpan.FromTicks((long)answerTimes.Average(time => time.Ticks)),
            summaries.Max(summary => summary.LongestStreak));
    }
}
