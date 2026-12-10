using Games.Domain.LocationChallenges;

namespace Games.Tests.Integration.Seeds;

internal static class LocationChallengeSeed
{
    public static readonly LocationChallenge SinglePointChallenge = new(
        "Lokacijski izazov", new ChallengeLocation(45.25, 19.85), 25,
        [new HiddenLocation(new ChallengeLocation(45.26, 19.86), "/images/hidden.png")]);

    public static readonly LocationChallenge ArchivedChallenge = new(
        "Arhivirani izazov", new ChallengeLocation(45.25, 19.85), 25,
        [new HiddenLocation(new ChallengeLocation(45.26, 19.86), "/images/archived.png")]);

    static LocationChallengeSeed()
    {
        SinglePointChallenge.Publish();
        ArchivedChallenge.Publish();
        ArchivedChallenge.Retire();
        ArchivedChallenge.Archive();
    }

    public static LocationChallenge[] All => [SinglePointChallenge, ArchivedChallenge];
}
