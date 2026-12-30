using FluentAssertions;
using Games.Domain.Duels;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Duels;

public sealed class DuelTests
{
    private static readonly DateTime OpenedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Location AtQuiz = new(45.2517, 19.8628);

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
        var quiz = CreatePublishedQuiz();
        var creatorId = Guid.NewGuid();
        var duel = new DuelOpening().Open(quiz, creatorId, AtQuiz, [], [], OpenedAt);
        new DuelOpening().JoinByCode(duel, quiz, Guid.NewGuid(), AtQuiz, [], OpenedAt.AddMinutes(1));

        var cancelling = () => duel.Cancel(creatorId);

        cancelling.Should().Throw<DomainException>();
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
