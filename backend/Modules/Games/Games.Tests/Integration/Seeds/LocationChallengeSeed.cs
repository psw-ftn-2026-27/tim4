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

    public static readonly LocationChallenge ParkChallenge = new(
        "Park", new ChallengeLocation(45.18, 19.84), 25,
        [new HiddenLocation(new ChallengeLocation(45.181, 19.84), "/images/park.png")]);

    public static readonly LocationChallenge BridgeChallenge = new(
        "Most", new ChallengeLocation(45.19, 19.84), 25,
        [new HiddenLocation(new ChallengeLocation(45.191, 19.84), "/images/bridge.png")]);

    public static readonly LocationChallenge RiversideChallenge = new(
        "Obala", new ChallengeLocation(45.20, 19.84), 25,
        [new HiddenLocation(new ChallengeLocation(45.201, 19.84), "/images/riverside.png")]);

    public static readonly LocationChallenge NorthParkChallenge = new(
        "Severni park", new ChallengeLocation(45.47, 19.84), 25,
        [new HiddenLocation(new ChallengeLocation(45.47, 19.841), "/images/north.png")]);

    public static readonly LocationChallenge NorthBridgeChallenge = new(
        "Severni most", new ChallengeLocation(45.471, 19.84), 25,
        [new HiddenLocation(new ChallengeLocation(45.471, 19.841), "/images/north.png")]);

    public static readonly LocationChallenge NorthRiversideChallenge = new(
        "Severna obala", new ChallengeLocation(45.472, 19.84), 25,
        [new HiddenLocation(new ChallengeLocation(45.472, 19.841), "/images/north.png")]);

    public static readonly LocationChallenge NorthSquareChallenge = new(
        "Severni trg", new ChallengeLocation(45.473, 19.84), 25,
        [new HiddenLocation(new ChallengeLocation(45.473, 19.841), "/images/north.png")]);

    static LocationChallengeSeed()
    {
        SinglePointChallenge.Publish();
        ParkChallenge.Publish();
        BridgeChallenge.Publish();
        RiversideChallenge.Publish();
        NorthParkChallenge.Publish();
        NorthBridgeChallenge.Publish();
        NorthRiversideChallenge.Publish();
        NorthSquareChallenge.Publish();
        ArchivedChallenge.Publish();
        ArchivedChallenge.Retire();
        ArchivedChallenge.Archive();
    }

    public static LocationChallenge[] UnassignedForDistrict =>
        [NorthParkChallenge, NorthBridgeChallenge, NorthRiversideChallenge, NorthSquareChallenge];

    public static LocationChallenge[] All =>
        [SinglePointChallenge, ArchivedChallenge, ParkChallenge, BridgeChallenge, RiversideChallenge, .. UnassignedForDistrict];
}
