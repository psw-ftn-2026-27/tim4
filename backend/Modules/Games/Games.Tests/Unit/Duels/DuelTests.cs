using FluentAssertions;
using Games.Domain.Duels;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Duels;

public sealed class DuelTests
{
    private static readonly DateTime OpenedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartedAt = OpenedAt.AddMinutes(1);
    private static readonly Location AtQuiz = new(45.2517, 19.8628);
    private static readonly Guid CreatorId = Guid.NewGuid();
    private static readonly Guid OpponentId = Guid.NewGuid();
    private static readonly int[] CorrectAnswer = [0, 1];
    private static readonly int[] WrongAnswer = [2];

    [Fact]
    public void Explorer_who_did_not_open_the_duel_cannot_cancel_it()
    {
        var duel = new DuelOpening().Open(CreatePublishedQuiz(), Guid.NewGuid(), AtQuiz, [], [], OpenedAt);

        var cancelling = () => duel.Cancel(Guid.NewGuid());

        cancelling.Should().Throw<DomainException>();
    }

    [Fact]
    public void Creator_cannot_cancel_a_duel_in_progress()
    {
        var duel = CreateStartedDuel();

        var cancelling = () => duel.Cancel(CreatorId);

        cancelling.Should().Throw<DomainException>();
    }

    [Fact]
    public void Duel_has_a_round_for_each_quiz_question_in_the_same_order()
    {
        var quiz = CreatePublishedQuiz();
        var duel = new DuelOpening().Open(quiz, CreatorId, AtQuiz, [], [], OpenedAt);

        new DuelOpening().JoinByCode(duel, quiz, OpponentId, AtQuiz, [], StartedAt);

        duel.Rounds.Select(round => round.Number).Should().Equal(Enumerable.Range(1, quiz.Questions.Count));
        duel.Rounds.Select(round => round.Question.Text).Should()
            .Equal(quiz.Questions.Select(question => question.Text));
    }

    [Theory]
    [InlineData(new[] { 0, 1 }, true)]
    [InlineData(new[] { 1, 0 }, true)]
    [InlineData(new[] { 0 }, false)]
    [InlineData(new[] { 0, 1, 2 }, false)]
    [InlineData(new[] { 2 }, false)]
    [InlineData(new int[] { }, false)]
    public void Answer_is_correct_only_when_every_correct_option_and_no_incorrect_one_is_selected(int[] selected,
        bool isCorrect)
    {
        var duel = CreateStartedDuel();

        duel.Answer(CreatorId, selected, StartedAt.AddSeconds(1));

        duel.Rounds[0].AnswerOf(CreatorId)!.IsCorrect.Should().Be(isCorrect);
    }

    [Fact]
    public void Player_cannot_answer_twice_in_the_same_round()
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, WrongAnswer, StartedAt.AddSeconds(1));

        var answering = () => duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(2));

        answering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Answer_more_than_ten_seconds_after_the_round_started_is_rejected()
    {
        var duel = CreateStartedDuel();

        var answering = () => duel.Answer(CreatorId, CorrectAnswer,
            StartedAt.AddSeconds(Duel.RoundLengthInSeconds).AddMilliseconds(1));

        answering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_who_answered_correctly_wins_the_round_the_other_did_not_answer()
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(1));

        var outcome = duel.Outcome(StartedAt.AddSeconds(Duel.RoundLengthInSeconds).AddMilliseconds(1));

        outcome.RoundWinners.Should().Equal(CreatorId);
    }

    [Fact]
    public void Faster_of_two_correct_answers_wins_the_round()
    {
        var duel = CreateStartedDuel();
        duel.Answer(OpponentId, CorrectAnswer, StartedAt.AddSeconds(1));
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(3));

        var outcome = duel.Outcome(StartedAt.AddSeconds(3));

        outcome.RoundWinners.Should().Equal(OpponentId);
    }

    [Theory]
    [InlineData(2999, null)]
    [InlineData(3000, 2)]
    public void Round_ends_as_soon_as_both_players_answer_and_the_next_starts_three_seconds_later(
        int millisecondsAfterLastAnswer, int? currentRound)
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(2));
        duel.Answer(OpponentId, WrongAnswer, StartedAt.AddSeconds(4));

        var outcome = duel.Outcome(StartedAt.AddSeconds(4).AddMilliseconds(millisecondsAfterLastAnswer));

        (outcome.CurrentRound?.Number).Should().Be(currentRound);
    }

    [Fact]
    public void Equal_number_of_won_rounds_is_a_draw()
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(1));
        duel.Answer(OpponentId, WrongAnswer, StartedAt.AddSeconds(2));
        duel.Answer(CreatorId, WrongAnswer, StartedAt.AddSeconds(6));
        duel.Answer(OpponentId, CorrectAnswer, StartedAt.AddSeconds(7));

        var outcome = duel.Outcome(StartedAt.AddMinutes(1));

        outcome.IsFinished.Should().BeTrue();
        outcome.WinnerId.Should().BeNull();
    }

    [Fact]
    public void Surrender_is_a_loss_for_the_player_who_surrendered_even_when_they_lead()
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(1));
        duel.Answer(OpponentId, WrongAnswer, StartedAt.AddSeconds(2));
        duel.Surrender(CreatorId, StartedAt.AddSeconds(6));

        var outcome = duel.Outcome(StartedAt.AddSeconds(6));

        outcome.IsFinished.Should().BeTrue();
        outcome.WinnerId.Should().Be(OpponentId);
    }

    [Fact]
    public void Rounds_that_ended_before_the_surrender_stay_in_the_score_and_the_running_one_is_not_played()
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(1));
        duel.Answer(OpponentId, WrongAnswer, StartedAt.AddSeconds(2));
        duel.Answer(OpponentId, CorrectAnswer, StartedAt.AddSeconds(6));
        duel.Surrender(CreatorId, StartedAt.AddSeconds(7));

        var outcome = duel.Outcome(StartedAt.AddMinutes(1));

        outcome.RoundWinners.Should().Equal(CreatorId);
    }

    [Fact]
    public void Player_cannot_answer_after_a_surrender()
    {
        var duel = CreateStartedDuel();
        duel.Surrender(CreatorId, StartedAt.AddSeconds(1));

        var answering = () => duel.Answer(OpponentId, CorrectAnswer, StartedAt.AddSeconds(2));

        answering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Surrendered_duel_is_a_loss_for_the_player_who_surrendered_and_the_rounds_after_it_are_not_played()
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(1));
        duel.Answer(OpponentId, WrongAnswer, StartedAt.AddSeconds(2));
        duel.Answer(OpponentId, CorrectAnswer, StartedAt.AddSeconds(6));
        duel.Surrender(CreatorId, StartedAt.AddSeconds(7));

        var summary = duel.PlayerSummary(CreatorId, StartedAt.AddMinutes(1));

        summary.Result.Should().Be(DuelResult.Loss);
        summary.PlayedRounds.Should().Be(1);
    }

    [Fact]
    public void Round_strip_of_a_surrendered_duel_has_only_the_rounds_played_before_the_surrender_in_order()
    {
        var duel = CreateStartedDuel();
        duel.Answer(CreatorId, CorrectAnswer, StartedAt.AddSeconds(1));
        duel.Answer(OpponentId, WrongAnswer, StartedAt.AddSeconds(2));
        duel.Answer(OpponentId, CorrectAnswer, StartedAt.AddSeconds(7));
        duel.Answer(CreatorId, WrongAnswer, StartedAt.AddSeconds(8));
        duel.Surrender(OpponentId, StartedAt.AddSeconds(25));

        var summary = duel.PlayerSummary(CreatorId, StartedAt.AddMinutes(1));

        summary.RoundStrip.Should().Equal(
            new DuelRoundResult(RoundWonBy.Player, TimeSpan.FromSeconds(1)),
            new DuelRoundResult(RoundWonBy.Opponent, TimeSpan.FromSeconds(2)),
            new DuelRoundResult(RoundWonBy.Nobody, null));
    }

    private static Duel CreateStartedDuel()
    {
        var quiz = CreatePublishedQuiz();
        var duel = new DuelOpening().Open(quiz, CreatorId, AtQuiz, [], [], OpenedAt);
        new DuelOpening().JoinByCode(duel, quiz, OpponentId, AtQuiz, [], StartedAt);
        return duel;
    }

    // Every question has two correct options and one incorrect, so an answer is correct only with both.
    private static Quiz CreatePublishedQuiz()
    {
        var quiz = new Quiz("Tajne tvrđave", "Odgovori na pitanja o Petrovaradinskoj tvrđavi.",
            Enumerable.Range(1, 4)
                .Select(number => new Question($"Pitanje {number} o tvrđavi", 100,
                    [
                        new AnswerOption("Sahat kula", true),
                        new AnswerOption("Ludvikov bastion", true),
                        new AnswerOption("Toranj sveta", false)
                    ]))
                .ToList(),
            AtQuiz, 150);
        quiz.Publish();
        return quiz;
    }
}
