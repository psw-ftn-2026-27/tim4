using FluentAssertions;
using Games.Domain.Duels;
using Games.Domain.Quizzes;
using Xunit;

namespace Games.Tests.Unit.Duels;

public sealed class RivalryCalculatorTests
{
    private static readonly DateTime FirstDuelStartedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SecondDuelStartedAt = FirstDuelStartedAt.AddHours(1);
    private static readonly DateTime Now = FirstDuelStartedAt.AddDays(1);
    private static readonly Location AtQuiz = new(45.2517, 19.8628);
    private static readonly Guid PlayerId = Guid.NewGuid();
    private static readonly Guid OpponentId = Guid.NewGuid();
    private static readonly int[] CorrectAnswer = [0];

    [Fact]
    public void Average_answer_time_leaves_out_the_rounds_the_player_did_not_answer()
    {
        var duel = PlayedDuel(PlayerId, OpponentId, FirstDuelStartedAt, null, null, null, null);
        duel.Answer(PlayerId, CorrectAnswer, RoundStart(FirstDuelStartedAt, 0).AddSeconds(2));
        duel.Answer(PlayerId, CorrectAnswer, RoundStart(FirstDuelStartedAt, 1).AddSeconds(4));

        var rivalry = new RivalryCalculator().Calculate(PlayerId, OpponentId, [duel], Now);

        rivalry.Player.AverageAnswerTime.Should().Be(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void Longest_streak_does_not_continue_from_one_duel_into_the_next()
    {
        var endsWithTwoWins = PlayedDuel(PlayerId, OpponentId, FirstDuelStartedAt, null, null, PlayerId, PlayerId);
        var startsWithTwoWins = PlayedDuel(PlayerId, OpponentId, SecondDuelStartedAt, PlayerId, PlayerId, null, null);

        var rivalry = new RivalryCalculator().Calculate(PlayerId, OpponentId, [endsWithTwoWins, startsWithTwoWins],
            Now);

        rivalry.Player.LongestStreak.Should().Be(2);
    }

    [Fact]
    public void Cancelled_expired_and_unfinished_duels_are_not_in_the_score()
    {
        var quiz = CreatePublishedQuiz();
        var finished = PlayedDuel(PlayerId, OpponentId, FirstDuelStartedAt, PlayerId, null, null, null);
        var cancelled = new DuelOpening().Open(quiz, PlayerId, AtQuiz, [], [], Now.AddMinutes(-1));
        cancelled.Cancel(PlayerId);
        var expired = new DuelOpening().Open(quiz, PlayerId, AtQuiz, [], [], Now.AddHours(-1));
        var unfinished = PlayedDuel(PlayerId, OpponentId, Now.AddSeconds(-1), null, null, null, null);

        var rivals = new RivalryCalculator().RivalsOf(PlayerId, [finished, cancelled, expired, unfinished], Now);

        rivals.Should().Equal(new Rival(OpponentId, 1, 0, 0));
    }

    [Fact]
    public void Correct_answer_percentage_is_taken_over_all_played_rounds_together()
    {
        var allCorrect = PlayedDuel(PlayerId, OpponentId, FirstDuelStartedAt, PlayerId, PlayerId, PlayerId, PlayerId);
        var surrenderedAfterOneRound = PlayedDuel(PlayerId, OpponentId, SecondDuelStartedAt, OpponentId, null, null,
            null);
        surrenderedAfterOneRound.Surrender(PlayerId, RoundStart(SecondDuelStartedAt, 1).AddSeconds(1));

        var rivalry = new RivalryCalculator().Calculate(PlayerId, OpponentId, [allCorrect, surrenderedAfterOneRound],
            Now);

        rivalry.Player.CorrectAnswerPercentage.Should().Be(80);
    }

    [Fact]
    public void Wins_against_the_same_opponent_add_up_whoever_opened_the_duel()
    {
        var openedByPlayer = PlayedDuel(PlayerId, OpponentId, FirstDuelStartedAt, PlayerId, null, null, null);
        var openedByOpponent = PlayedDuel(OpponentId, PlayerId, SecondDuelStartedAt, PlayerId, null, null, null);

        var rivals = new RivalryCalculator().RivalsOf(PlayerId, [openedByPlayer, openedByOpponent], Now);

        rivals.Should().Equal(new Rival(OpponentId, 2, 0, 0));
    }

    // Each round's winner answers correctly a second into the round and the other player does not answer, so every
    // round runs until its deadline. A null winner leaves the round without answers.
    private static Duel PlayedDuel(Guid creatorId, Guid opponentId, DateTime startedAt, params Guid?[] roundWinners)
    {
        var quiz = CreatePublishedQuiz();
        var duel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [], [], startedAt.AddMinutes(-1));
        new DuelOpening().JoinByCode(duel, quiz, opponentId, AtQuiz, [], startedAt);
        for (var index = 0; index < roundWinners.Length; index++)
        {
            if (roundWinners[index] is Guid winnerId)
            {
                duel.Answer(winnerId, CorrectAnswer, RoundStart(startedAt, index).AddSeconds(1));
            }
        }
        return duel;
    }

    // The start of a round when every earlier round ran until its deadline.
    private static DateTime RoundStart(DateTime startedAt, int index)
    {
        return startedAt.AddSeconds(index * (Duel.RoundLengthInSeconds + Duel.PauseBetweenRoundsInSeconds));
    }

    // Every question has one correct option, the first.
    private static Quiz CreatePublishedQuiz()
    {
        var quiz = new Quiz("Tajne tvrđave", "Odgovori na pitanja o Petrovaradinskoj tvrđavi.",
            Enumerable.Range(1, 4)
                .Select(number => new Question($"Pitanje {number} o tvrđavi", 100,
                    [new AnswerOption("Sahat kula", true), new AnswerOption("Toranj sveta", false)]))
                .ToList(),
            AtQuiz, 150);
        quiz.Publish();
        return quiz;
    }
}
