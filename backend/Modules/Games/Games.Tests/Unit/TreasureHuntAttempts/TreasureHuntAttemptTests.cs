using FluentAssertions;
using Games.Domain.Experience;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntAttempts;

public sealed class TreasureHuntAttemptTests
{
    private static readonly DateTime StartedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FinishedAt = new(2026, 12, 1, 11, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Quiz_with_exactly_half_correct_answers_is_solved_and_unlocks_the_next_challenge()
    {
        var hunt = CreatePublishedHunt();
        var attempt = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), StartedAt);
        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[0].Id, [0]);
        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[1].Id, [0]);
        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[2].Id, [1]);

        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[3].Id, [1]);

        attempt.IsUnlocked(hunt.LocationChallenges[0].OrderNumber).Should().BeTrue();
    }

    [Fact]
    public void Quiz_with_fewer_than_half_correct_answers_stays_unsolved_and_keeps_its_answers_for_the_score()
    {
        var hunt = CreatePublishedHunt();
        var attempt = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), StartedAt);
        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[0].Id, [0]);
        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[1].Id, [1]);
        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[2].Id, [1]);

        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[3].Id, [1]);

        attempt.IsUnlocked(hunt.LocationChallenges[0].OrderNumber).Should().BeFalse();
        attempt.IsQuizRoundFailed(hunt).Should().BeTrue();
        attempt.CorrectQuizAnswerCount().Should().Be(1);
    }

    [Fact]
    public void First_answer_after_a_failed_round_starts_a_new_round_from_zero()
    {
        var hunt = CreatePublishedHunt();
        var attempt = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), StartedAt);
        foreach (var question in hunt.Quiz.Questions)
        {
            attempt.AnswerQuestion(hunt, question.Id, [1]);
        }

        attempt.AnswerQuestion(hunt, hunt.Quiz.Questions[0].Id, [0]);

        attempt.QuizAnswers.Should().ContainSingle().Which.Should().Be(new HuntAnswer(hunt.Quiz.Questions[0].Id, true));
        attempt.IsQuizRoundFailed(hunt).Should().BeFalse();
    }

    [Fact]
    public void Point_of_a_challenge_that_is_not_unlocked_yet_is_not_recognized()
    {
        var hunt = CreatePublishedHunt();
        var attempt = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), StartedAt);
        var point = hunt.LocationChallenges[0].HiddenLocations[0];

        var checking = () => attempt.CheckLocation(hunt, point.PointId, point.Location(), FinishedAt);

        checking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Finding_the_last_point_of_the_last_challenge_completes_the_hunt_and_awards_its_xp()
    {
        var hunt = CreatePublishedHunt();
        var attempt = StartAtLastChallenge(hunt);
        var lastPoint = hunt.LocationChallenges[^1].HiddenLocations[0];

        var award = attempt.CheckLocation(hunt, lastPoint.PointId, lastPoint.Location(), FinishedAt);

        attempt.CompletedAt.Should().Be(FinishedAt);
        award.Should().NotBeNull();
        award!.Source.Should().Be(XpSource.TreasureHunt);
        award.SourceId.Should().Be(hunt.Id);
        award.Xp.Should().Be(hunt.XpReward);
    }

    [Fact]
    public void Completed_hunt_does_not_award_its_xp_again()
    {
        var hunt = CreatePublishedHunt();
        var attempt = StartAtLastChallenge(hunt);
        var lastPoint = hunt.LocationChallenges[^1].HiddenLocations[0];
        attempt.CheckLocation(hunt, lastPoint.PointId, lastPoint.Location(), FinishedAt);

        var checkingAgain = () => attempt.CheckLocation(hunt, lastPoint.PointId, lastPoint.Location(), FinishedAt);

        checkingAgain.Should().Throw<DomainException>();
    }

    [Fact]
    public void Attempt_in_a_retired_hunt_can_be_completed()
    {
        var hunt = CreatePublishedHunt();
        var attempt = StartAtLastChallenge(hunt);
        hunt.Retire();
        var lastPoint = hunt.LocationChallenges[^1].HiddenLocations[0];

        var award = attempt.CheckLocation(hunt, lastPoint.PointId, lastPoint.Location(), FinishedAt);

        attempt.CompletedAt.Should().Be(FinishedAt);
        award.Should().NotBeNull();
    }

    private static TreasureHuntAttempt StartAtLastChallenge(TreasureHunt hunt)
    {
        var attempt = hunt.StartAttempt(Guid.NewGuid(), hunt.StartPoint(), StartedAt);
        foreach (var question in hunt.Quiz.Questions)
        {
            attempt.AnswerQuestion(hunt, question.Id, [0]);
        }
        var firstPoint = hunt.LocationChallenges[0].HiddenLocations[0];
        attempt.CheckLocation(hunt, firstPoint.PointId, firstPoint.Location(), StartedAt.AddMinutes(20));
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
