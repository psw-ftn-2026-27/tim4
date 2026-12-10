using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public sealed class HuntArchivingTests
{
    [Fact]
    public void Hunt_cannot_be_archived_while_any_of_its_attempts_is_in_progress()
    {
        var hunt = CreatePublishedHunt();
        var attemptInProgress = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(),
            new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        hunt.Retire();

        var archiving = () => new HuntArchiving().Archive(hunt, [attemptInProgress]);

        archiving.Should().Throw<DomainException>();
        hunt.Status.Should().Be(TreasureHuntStatus.Retired);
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
