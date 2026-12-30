using FluentAssertions;
using Games.Domain.Duels;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Duels;

public sealed class DuelOpeningTests
{
    private static readonly DateTime OpenedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Location AtQuiz = new(45.2517, 19.8628);
    private static readonly Location FarFromQuiz = new(45.1453, 19.8125);

    [Fact]
    public void Explorer_out_of_quiz_range_cannot_open_a_duel()
    {
        var quiz = CreatePublishedQuiz();

        var opening = () => new DuelOpening().Open(quiz, Guid.NewGuid(), FarFromQuiz, [], [], OpenedAt);

        opening.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_with_an_open_duel_cannot_open_a_new_one()
    {
        var quiz = CreatePublishedQuiz();
        var creatorId = Guid.NewGuid();
        var openDuel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [], [], OpenedAt);

        var opening = () => new DuelOpening().Open(quiz, creatorId, AtQuiz, [openDuel], [openDuel.Code],
            OpenedAt.AddMinutes(1));

        opening.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_whose_open_duel_expired_can_open_a_new_one()
    {
        var quiz = CreatePublishedQuiz();
        var creatorId = Guid.NewGuid();
        var expiredDuel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [], [], OpenedAt);

        var duel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [expiredDuel], [],
            OpenedAt.AddMinutes(Duel.JoinPeriodInMinutes).AddSeconds(1));

        duel.Status.Should().Be(DuelStatus.Open);
    }

    [Fact]
    public void Explorer_with_a_duel_in_progress_cannot_join_another()
    {
        var quiz = CreatePublishedQuiz();
        var playerId = Guid.NewGuid();
        var duelInProgress = new DuelOpening().Open(quiz, Guid.NewGuid(), AtQuiz, [], [], OpenedAt);
        var otherDuel = new DuelOpening().Open(quiz, Guid.NewGuid(), AtQuiz, [], [duelInProgress.Code], OpenedAt);
        new DuelOpening().JoinByCode(duelInProgress, quiz, playerId, AtQuiz, [], OpenedAt.AddMinutes(1));

        var joining = () => new DuelOpening().JoinByCode(otherDuel, quiz, playerId, AtQuiz, [duelInProgress],
            OpenedAt.AddMinutes(1).AddSeconds(5));

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_whose_duel_has_finished_can_open_a_new_one()
    {
        var quiz = CreatePublishedQuiz();
        var creatorId = Guid.NewGuid();
        var finishedDuel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [], [], OpenedAt);
        new DuelOpening().JoinByCode(finishedDuel, quiz, Guid.NewGuid(), AtQuiz, [], OpenedAt.AddMinutes(1));

        var duel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [finishedDuel], [], OpenedAt.AddMinutes(2));

        duel.Status.Should().Be(DuelStatus.Open);
    }

    [Fact]
    public void New_duel_gets_a_code_that_is_not_among_the_codes_of_open_duels()
    {
        var quiz = CreatePublishedQuiz();
        var openCodes = Enumerable.Range(0, 10_000)
            .Select(number => new DuelCode(number.ToString("D4")))
            .Where(code => code.Value != "4271")
            .ToList();

        var duel = new DuelOpening().Open(quiz, Guid.NewGuid(), AtQuiz, [], openCodes, OpenedAt);

        duel.Code.Value.Should().Be("4271");
    }

    [Fact]
    public void Explorer_cannot_join_their_own_duel()
    {
        var quiz = CreatePublishedQuiz();
        var creatorId = Guid.NewGuid();
        var duel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [], [], OpenedAt);

        var joining = () => new DuelOpening().JoinByCode(duel, quiz, creatorId, AtQuiz, [duel], OpenedAt.AddMinutes(1));

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Duel_in_progress_does_not_accept_another_player()
    {
        var quiz = CreatePublishedQuiz();
        var duel = new DuelOpening().Open(quiz, Guid.NewGuid(), AtQuiz, [], [], OpenedAt);
        new DuelOpening().JoinByCode(duel, quiz, Guid.NewGuid(), AtQuiz, [], OpenedAt.AddMinutes(1));

        var joining = () => new DuelOpening().JoinByCode(duel, quiz, Guid.NewGuid(), AtQuiz, [],
            OpenedAt.AddMinutes(2));

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Open_duel_older_than_ten_minutes_does_not_accept_an_opponent()
    {
        var quiz = CreatePublishedQuiz();
        var duel = new DuelOpening().Open(quiz, Guid.NewGuid(), AtQuiz, [], [], OpenedAt);

        var joining = () => new DuelOpening().JoinByCode(duel, quiz, Guid.NewGuid(), AtQuiz, [],
            OpenedAt.AddMinutes(10).AddSeconds(1));

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_out_of_quiz_range_cannot_join_a_duel()
    {
        var quiz = CreatePublishedQuiz();
        var duel = new DuelOpening().Open(quiz, Guid.NewGuid(), AtQuiz, [], [], OpenedAt);

        var joining = () => new DuelOpening().JoinByCode(duel, quiz, Guid.NewGuid(), FarFromQuiz, [],
            OpenedAt.AddMinutes(1));

        joining.Should().Throw<DomainException>();
    }

    private static Quiz CreatePublishedQuiz()
    {
        var quiz = new Quiz("Tajne tvrđave", "Odgovori na pitanja o Petrovaradinskoj tvrđavi.",
            Enumerable.Range(0, 4)
                .Select(_ => new Question("Kako se zove čuveni sat na tvrđavi?", 100,
                    [new AnswerOption("Sahat kula", true), new AnswerOption("Toranj sveta", false)]))
                .ToList(),
            AtQuiz, 150);
        quiz.Publish();
        return quiz;
    }
}
