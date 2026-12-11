using FluentAssertions;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public sealed class HuntQuizTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Hunt_quiz_with_fewer_than_four_questions_cannot_be_created(int questionCount)
    {
        var questions = Enumerable.Range(0, questionCount)
            .Select(_ => new HuntQuestion("Kako se zove čuveni sat na tvrđavi?",
                [new AnswerOption("Sahat kula", true), new AnswerOption("Toranj sveta", false)]))
            .ToList();

        var creation = () => new HuntQuiz(questions, new Location(45.2517, 19.8628), 150);

        creation.Should().Throw<DomainException>();
    }
}
