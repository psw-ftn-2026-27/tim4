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

    [Theory]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Retired)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Only_a_draft_hunt_can_be_published(TreasureHuntStatus status)
    {
        var hunt = CreateHuntIn(status);

        var publishing = () => hunt.Publish(new HuntPricing(HuntPricingType.Free, null));

        publishing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Draft_hunt_is_published()
    {
        var hunt = CreateHuntIn(TreasureHuntStatus.Draft);

        hunt.Publish(new HuntPricing(HuntPricingType.Paid, 500));

        hunt.Status.Should().Be(TreasureHuntStatus.Published);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Draft)]
    [InlineData(TreasureHuntStatus.Retired)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Only_a_published_hunt_can_be_retired(TreasureHuntStatus status)
    {
        var hunt = CreateHuntIn(status);

        var retiring = () => hunt.Retire();

        retiring.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_hunt_is_retired()
    {
        var hunt = CreateHuntIn(TreasureHuntStatus.Published);

        hunt.Retire();

        hunt.Status.Should().Be(TreasureHuntStatus.Retired);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Draft)]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Only_a_retired_hunt_can_be_archived(TreasureHuntStatus status)
    {
        var hunt = CreateHuntIn(status);

        var archiving = () => hunt.Archive();

        archiving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Retired_hunt_is_archived()
    {
        var hunt = CreateHuntIn(TreasureHuntStatus.Retired);

        hunt.Archive();

        hunt.Status.Should().Be(TreasureHuntStatus.Archived);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Draft)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Draft_and_archived_hunts_can_be_deleted(TreasureHuntStatus status)
    {
        var hunt = CreateHuntIn(status);

        var deleting = () => hunt.EnsureCanBeDeleted();

        deleting.Should().NotThrow();
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Retired)]
    public void Published_and_retired_hunts_cannot_be_deleted(TreasureHuntStatus status)
    {
        var hunt = CreateHuntIn(status);

        var deleting = () => hunt.EnsureCanBeDeleted();

        deleting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_hunt_cannot_be_edited()
    {
        var hunt = CreateHuntIn(TreasureHuntStatus.Published);

        var editing = () => hunt.Edit("Blago Dunava", "Prati tragove duž keja.", 500,
            CreateQuiz(), CreateLocationChallenges(2));

        editing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Hunt_cannot_be_started_outside_the_range_of_its_start_point()
    {
        var hunt = CreateHuntIn(TreasureHuntStatus.Published);

        var starting = () => hunt.StartAttempt(Guid.NewGuid(), new Location(45.2600, 19.8628), DateTime.UtcNow);

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Retired_hunt_cannot_be_started()
    {
        var hunt = CreateHuntIn(TreasureHuntStatus.Retired);

        var starting = () => hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), DateTime.UtcNow);

        starting.Should().Throw<DomainException>();
    }

    private static TreasureHunt CreateHuntIn(TreasureHuntStatus status)
    {
        var hunt = new TreasureHunt("Blago Petrovaradina", "Prati tragove do blaga.", 300,
            CreateQuiz(), CreateLocationChallenges(2));
        if (status != TreasureHuntStatus.Draft)
        {
            hunt.Publish(new HuntPricing(HuntPricingType.Free, null));
        }
        if (status == TreasureHuntStatus.Retired || status == TreasureHuntStatus.Archived)
        {
            hunt.Retire();
        }
        if (status == TreasureHuntStatus.Archived)
        {
            hunt.Archive();
        }
        return hunt;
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
