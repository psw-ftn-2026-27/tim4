using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntAttempts;

public sealed class HuntStartingTests
{
    private static readonly DateTime StartedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime AnsweredAt = new(2026, 12, 1, 10, 10, 0, DateTimeKind.Utc);
    private static readonly HuntAccess FreeAccess = new(null, isPurchased: false);

    [Fact]
    public void Explorer_with_an_attempt_in_progress_cannot_start_a_new_one()
    {
        var hunt = CreatePublishedHunt();
        var userId = Guid.NewGuid();
        var attemptInProgress = hunt.StartAttempt(userId, hunt.StartPoint(), StartedAt);

        var starting = () => new HuntStarting().Start(hunt, [attemptInProgress], FreeAccess, userId,
            hunt.StartPoint(), StartedAt.AddHours(1));

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_who_completed_the_hunt_cannot_start_it_again()
    {
        var hunt = CreatePublishedHunt();
        var userId = Guid.NewGuid();
        var completedAttempt = hunt.StartAttempt(userId, hunt.StartPoint(), StartedAt);
        foreach (var question in hunt.Quiz.Questions)
        {
            completedAttempt.AnswerQuestion(hunt, question.Id, [0], AnsweredAt);
        }
        foreach (var challenge in hunt.LocationChallenges)
        {
            var point = challenge.HiddenLocations[0];
            completedAttempt.CheckLocation(hunt, point.PointId, point.Location(), StartedAt.AddMinutes(30));
        }

        var starting = () => new HuntStarting().Start(hunt, [completedAttempt], FreeAccess, userId,
            hunt.StartPoint(), StartedAt.AddDays(1));

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_with_an_abandoned_attempt_can_start_a_new_one()
    {
        var hunt = CreatePublishedHunt();
        var userId = Guid.NewGuid();
        var abandonedAttempt = hunt.StartAttempt(userId, hunt.StartPoint(), StartedAt);
        abandonedAttempt.Abandon();
        var restartedAt = StartedAt.AddDays(1);

        var attempt = new HuntStarting().Start(hunt, [abandonedAttempt], FreeAccess, userId, hunt.StartPoint(),
            restartedAt);

        attempt.Id.Should().NotBe(abandonedAttempt.Id);
        attempt.StartedAt.Should().Be(restartedAt);
        attempt.CurrentOrder.Should().Be(TreasureHunt.QuizOrderNumber);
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
