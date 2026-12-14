using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public sealed class HuntArchivingTests
{
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ArchivedAt = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Hunt_cannot_be_archived_while_any_of_its_attempts_is_in_progress()
    {
        var hunt = CreatePublishedHunt();
        var attemptInProgress = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), Start);
        hunt.Retire();

        var archiving = () => new HuntArchiving().Archive(hunt, [attemptInProgress], ArchivedAt);

        archiving.Should().Throw<DomainException>();
        hunt.Status.Should().Be(TreasureHuntStatus.Retired);
    }

    [Fact]
    public void Three_explorers_with_the_shortest_durations_get_the_gold_silver_and_bronze_badges()
    {
        var hunt = CreatePublishedHunt();
        var ninetyMinutes = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(90));
        var fortyFiveMinutes = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(45));
        var twoHours = CompleteAttempt(hunt, Start, TimeSpan.FromHours(2));
        var sixtyMinutes = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(60));
        hunt.Retire();

        var badges = new HuntArchiving().Archive(hunt, [ninetyMinutes, fortyFiveMinutes, twoHours, sixtyMinutes],
            ArchivedAt);

        badges.Select(badge => (badge.UserId, badge.Place.Value, badge.Name())).Should().Equal(
            (fortyFiveMinutes.UserId, 1, "Zlatni tragač – Blago Petrovaradina"),
            (sixtyMinutes.UserId, 2, "Srebrni tragač – Blago Petrovaradina"),
            (ninetyMinutes.UserId, 3, "Bronzani tragač – Blago Petrovaradina"));
        badges.Select(badge => badge.Place.ImageUrl()).Should().OnlyHaveUniqueItems();
        badges.Should().OnlyContain(badge => badge.HuntId == hunt.Id && badge.AwardedAt == ArchivedAt);
        hunt.Status.Should().Be(TreasureHuntStatus.Archived);
    }

    [Fact]
    public void Every_explorer_who_completed_the_hunt_gets_a_badge_when_fewer_than_three_did()
    {
        var hunt = CreatePublishedHunt();
        var slower = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(80));
        var faster = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(50));
        hunt.Retire();

        var badges = new HuntArchiving().Archive(hunt, [slower, faster], ArchivedAt);

        badges.Select(badge => (badge.UserId, badge.Place.Value)).Should().Equal((faster.UserId, 1), (slower.UserId, 2));
    }

    [Fact]
    public void With_equal_durations_the_explorer_who_completed_earlier_gets_the_better_place()
    {
        var hunt = CreatePublishedHunt();
        var completedLater = CompleteAttempt(hunt, Start.AddDays(1), TimeSpan.FromMinutes(60));
        var completedEarlier = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(60));
        hunt.Retire();

        var badges = new HuntArchiving().Archive(hunt, [completedLater, completedEarlier], ArchivedAt);

        badges.Select(badge => (badge.UserId, badge.Place.Value)).Should()
            .Equal((completedEarlier.UserId, 1), (completedLater.UserId, 2));
    }

    [Fact]
    public void Abandoned_attempts_get_no_badge()
    {
        var hunt = CreatePublishedHunt();
        var abandoned = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), Start);
        abandoned.Abandon();
        var completed = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(70));
        hunt.Retire();

        var badges = new HuntArchiving().Archive(hunt, [abandoned, completed], ArchivedAt);

        badges.Select(badge => badge.UserId).Should().Equal(completed.UserId);
    }

    [Fact]
    public void Already_archived_hunt_cannot_be_archived_again_so_its_badges_are_not_awarded_twice()
    {
        var hunt = CreatePublishedHunt();
        var completed = CompleteAttempt(hunt, Start, TimeSpan.FromMinutes(70));
        hunt.Retire();
        new HuntArchiving().Archive(hunt, [completed], ArchivedAt);

        var archivingAgain = () => new HuntArchiving().Archive(hunt, [completed], ArchivedAt.AddHours(1));

        archivingAgain.Should().Throw<DomainException>();
    }

    private static TreasureHuntAttempt CompleteAttempt(TreasureHunt hunt, DateTime startedAt, TimeSpan duration)
    {
        var attempt = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), startedAt);
        foreach (var question in hunt.Quiz.Questions)
        {
            attempt.AnswerQuestion(hunt, question.Id, [0], startedAt.AddMinutes(1));
        }
        var firstPoint = hunt.LocationChallenges[0].HiddenLocations[0];
        attempt.CheckLocation(hunt, firstPoint.PointId, firstPoint.Location(), startedAt.AddMinutes(2));
        var lastPoint = hunt.LocationChallenges[1].HiddenLocations[0];
        attempt.CheckLocation(hunt, lastPoint.PointId, lastPoint.Location(), startedAt + duration);
        return attempt;
    }

    private static TreasureHunt CreatePublishedHunt()
    {
        var hunt = new TreasureHunt("Blago Petrovaradina", "Prati tragove do blaga.", 300,
            new HuntQuiz(
                Enumerable.Range(0, 4)
                    .Select(_ => new HuntQuestion("Kako se zove čuveni sat na tvrđavi?",
                        [new AnswerOption("Sahat kula", true), new AnswerOption("Toranj sveta", false)]))
                    .ToList(),
                new Location(45.2517, 19.8628), 150),
            [
                new HuntLocationChallenge(new ChallengeLocation(45.2530, 19.8610),
                    [new HiddenLocation(new ChallengeLocation(45.2535, 19.8615), "/images/trag-kapija.png")]),
                new HuntLocationChallenge(new ChallengeLocation(45.2560, 19.8580),
                    [new HiddenLocation(new ChallengeLocation(45.2565, 19.8585), "/images/trag-most.png")])
            ]);
        hunt.Publish(new HuntPricing(HuntPricingType.Free, null));
        return hunt;
    }
}
