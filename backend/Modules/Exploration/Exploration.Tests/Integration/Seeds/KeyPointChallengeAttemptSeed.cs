using Games.Domain.LocationChallenges;
using Games.Tests.Integration.Seeds;

namespace Exploration.Tests.Integration.Seeds;

// Games attempts of tourists known only to this module, so that Exploration learns through Games'
// contract that a tourist solved the challenge bound to a key point before starting the tour.
internal static class KeyPointChallengeAttemptSeed
{
    public static readonly LocationChallengeAttempt TouristWhoSolvedLocationChallengeBeforeTourCompletedAttempt;

    static KeyPointChallengeAttemptSeed()
    {
        var challenge = LocationChallengeSeed.SinglePointChallenge;
        var start = new ChallengeLocation(challenge.StartLatitude, challenge.StartLongitude);
        var point = challenge.HiddenLocations[0];
        TouristWhoSolvedLocationChallengeBeforeTourCompletedAttempt = challenge.Activate(TourExecutionSeed.TouristWhoSolvedLocationChallengeBeforeTour, start, 0);
        TouristWhoSolvedLocationChallengeBeforeTourCompletedAttempt.CheckLocation(challenge, point.PointId, point.Location(), DateTime.UnixEpoch);
    }

    public static LocationChallengeAttempt[] All => [TouristWhoSolvedLocationChallengeBeforeTourCompletedAttempt];
}
