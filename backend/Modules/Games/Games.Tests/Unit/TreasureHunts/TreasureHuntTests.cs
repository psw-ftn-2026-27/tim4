using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public sealed class TreasureHuntTests
{
    [Theory]
    [InlineData("", "Prati tragove do blaga.", 300)]
    [InlineData("   ", "Prati tragove do blaga.", 300)]
    [InlineData("Blago Petrovaradina", "", 300)]
    [InlineData("Blago Petrovaradina", "   ", 300)]
    [InlineData("Blago Petrovaradina", "Prati tragove do blaga.", 0)]
    [InlineData("Blago Petrovaradina", "Prati tragove do blaga.", -1)]
    public void Hunt_without_a_name_or_description_or_with_xp_that_is_not_positive_cannot_be_created(
        string name, string description, int xpReward)
    {
        var creation = () => new TreasureHunt(name, description, xpReward, CreateQuiz(), CreateLocationChallenges(2));

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Hunt_with_fewer_than_two_location_challenges_cannot_be_created(int locationChallengeCount)
    {
        var creation = () => new TreasureHunt("Blago Petrovaradina", "Prati tragove do blaga.", 300,
            CreateQuiz(), CreateLocationChallenges(locationChallengeCount));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Quiz_is_the_first_challenge_and_location_challenges_are_numbered_in_the_given_order()
    {
        var quiz = CreateQuiz();
        var locationChallenges = CreateLocationChallenges(3);

        var hunt = new TreasureHunt("Blago Petrovaradina", "Prati tragove do blaga.", 300, quiz, locationChallenges);

        hunt.Quiz.Should().BeSameAs(quiz);
        hunt.LocationChallenges.Should().Equal(locationChallenges);
        hunt.LocationChallenges.Select(challenge => challenge.OrderNumber).Should().Equal(2, 3, 4);
    }

    [Fact]
    public void Photo_of_a_point_that_does_not_belong_to_the_hunt_cannot_be_kept()
    {
        var hunt = new TreasureHunt("Blago Petrovaradina", "Prati tragove do blaga.", 300,
            CreateQuiz(), CreateLocationChallenges(2));

        var keeping = () => hunt.PhotoOf(Guid.NewGuid());

        keeping.Should().Throw<DomainException>();
    }

    private static HuntQuiz CreateQuiz() => new(
        Enumerable.Range(0, 4)
            .Select(_ => new HuntQuestion("Kako se zove čuveni sat na tvrđavi?",
                [new AnswerOption("Sahat kula", true), new AnswerOption("Toranj sveta", false)]))
            .ToList(),
        new Location(45.2517, 19.8628), 150);

    private static List<HuntLocationChallenge> CreateLocationChallenges(int count) =>
        Enumerable.Range(0, count)
            .Select(index => new HuntLocationChallenge(new ChallengeLocation(45.25 + index * 0.01, 19.86),
                [new HiddenLocation(new ChallengeLocation(45.255 + index * 0.01, 19.86), $"/images/trag-{index}.png")]))
            .ToList();
}
