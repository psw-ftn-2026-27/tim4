using Games.Application.Duels;
using Games.Application.Quizzes;
using Games.Domain.Duels;
using Identity.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.DuelPlaying;

public sealed class DuelPlayingQueries
{
    private readonly IDuelRepository _duels;
    private readonly IQuizRepository _quizzes;
    private readonly IIdentityApi _identityApi;

    public DuelPlayingQueries(IDuelRepository duels, IQuizRepository quizzes, IIdentityApi identityApi)
    {
        _duels = duels;
        _quizzes = quizzes;
        _identityApi = identityApi;
    }

    // Only a participant finds the duel; for anyone else it does not exist. The rounds and the outcome are
    // derived from the time in Duel.Outcome, so the duel is loaded as an aggregate and nothing is saved.
    public async Task<DuelDto> GetDuelAsync(Guid duelId, Guid playerId)
    {
        var duel = await _duels.GetForParticipantAsync(duelId, playerId)
            ?? throw new NotFoundException("Duel ne postoji.");
        var quiz = await _quizzes.GetByIdAsync(duel.QuizId)
            ?? throw new NotFoundException("Duel ne postoji.");
        var now = DateTime.UtcNow;
        var outcome = duel.Outcome(now);
        var participantIds = new[] { duel.CreatorId, duel.OpponentId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();
        var explorers = await _identityApi.GetExplorersByIdsAsync(participantIds);
        var emails = explorers.ToDictionary(explorer => explorer.Id, explorer => explorer.Email);
        return new DuelDto(
            duel.Id,
            duel.Code.Value,
            StateOf(duel, outcome, now),
            quiz.Name,
            duel.CreatorId,
            emails.GetValueOrDefault(duel.CreatorId),
            duel.OpponentId,
            duel.OpponentId is Guid opponentId ? emails.GetValueOrDefault(opponentId) : null,
            duel.Rounds.Count,
            outcome.ScoreOf(duel.CreatorId),
            duel.OpponentId is Guid joinedId ? outcome.ScoreOf(joinedId) : 0,
            RoundOf(duel, outcome, playerId),
            outcome.WinnerId,
            duel.SurrenderedBy);
    }

    private static DuelState StateOf(Duel duel, DuelOutcome outcome, DateTime now)
    {
        return duel.Status switch
        {
            DuelStatus.Cancelled => DuelState.Cancelled,
            DuelStatus.InProgress => outcome.IsFinished ? DuelState.Finished : DuelState.InProgress,
            _ => duel.IsExpired(now) ? DuelState.Expired : DuelState.Open
        };
    }

    // While a round runs, only whether the other player has answered is shown; the correct options, the
    // other player's selection and the winner of the round are shown only once it has ended.
    private static DuelRoundDto? RoundOf(Duel duel, DuelOutcome outcome, Guid playerId)
    {
        if (outcome.CurrentRound is DuelRound running)
        {
            return new DuelRoundDto(running.Number, running.Question.Text, OptionsOf(running), false,
                outcome.CurrentRoundDeadline, running.AnswerOf(playerId)?.Selected.ToList(),
                OtherAnswerOf(running, playerId) is not null, null, null, null);
        }
        if (outcome.RoundWinners.Count == 0)
        {
            return null;
        }

        var ended = duel.Rounds[outcome.RoundWinners.Count - 1];
        return new DuelRoundDto(ended.Number, ended.Question.Text, OptionsOf(ended), true, null,
            ended.AnswerOf(playerId)?.Selected.ToList(), OtherAnswerOf(ended, playerId) is not null,
            OtherAnswerOf(ended, playerId)?.Selected.ToList(), ended.Question.CorrectOptions().ToList(),
            outcome.RoundWinners[^1]);
    }

    private static List<string> OptionsOf(DuelRound round)
    {
        return round.Question.Options.Select(option => option.Text).ToList();
    }

    private static DuelAnswer? OtherAnswerOf(DuelRound round, Guid playerId)
    {
        return round.Answers.SingleOrDefault(answer => answer.PlayerId != playerId);
    }
}
