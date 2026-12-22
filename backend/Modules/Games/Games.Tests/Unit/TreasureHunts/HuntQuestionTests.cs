using FluentAssertions;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public sealed class HuntQuestionTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Hunt_question_without_a_correct_or_without_an_incorrect_option_cannot_be_created(
        bool firstIsCorrect, bool secondIsCorrect)
    {
        var creation = () => new HuntQuestion("Iznad koje reke se nalazi tvrđava?",
            [new AnswerOption("Dunav", firstIsCorrect), new AnswerOption("Sava", secondIsCorrect)]);

        creation.Should().Throw<DomainException>();
    }
}
