using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class TreasureHuntAttemptSeed
{
    public static readonly TreasureHuntAttempt ExplorerDanubeAttemptAtQuiz;
    public static readonly TreasureHuntAttempt ExplorerBridgeAttemptAbandoned;
    public static readonly TreasureHuntAttempt ExplorerBridgeAttemptCompletedInNinetyMinutes;
    public static readonly TreasureHuntAttempt SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes;
    public static readonly TreasureHuntAttempt ExplorerParkAttemptPastDeadline;
    public static readonly TreasureHuntAttempt SecondExplorerCastleAttemptAtLastChallenge =
        TreasureHuntSeed.SecondExplorerCastleAttemptAtLastChallenge;
    public static readonly TreasureHuntAttempt SecondExplorerLakeAttemptCompletedInFortyMinutes =
        TreasureHuntSeed.SecondExplorerLakeAttemptCompletedInFortyMinutes;
    public static readonly TreasureHuntAttempt ExplorerLakeAttemptCompletedInFiftyMinutes =
        TreasureHuntSeed.ExplorerLakeAttemptCompletedInFiftyMinutes;
    public static readonly TreasureHuntAttempt ThirdExplorerLakeAttemptCompletedInSeventyMinutes =
        TreasureHuntSeed.ThirdExplorerLakeAttemptCompletedInSeventyMinutes;
    public static readonly TreasureHuntAttempt FourthExplorerLakeAttemptCompletedInNinetyMinutes =
        TreasureHuntSeed.FourthExplorerLakeAttemptCompletedInNinetyMinutes;
    public static readonly TreasureHuntAttempt ExplorerVineyardAttemptCompletedInThirtyMinutes =
        TreasureHuntSeed.ExplorerVineyardAttemptCompletedInThirtyMinutes;
    public static readonly TreasureHuntAttempt SecondExplorerVineyardAttemptCompletedInSixtyMinutes =
        TreasureHuntSeed.SecondExplorerVineyardAttemptCompletedInSixtyMinutes;

    static TreasureHuntAttemptSeed()
    {
        var now = DateTime.UtcNow;

        var danube = TreasureHuntSeed.PublishedDanubeHunt;
        ExplorerDanubeAttemptAtQuiz = danube.StartAttempt(WellKnownUsers.Explorer, danube.StartPoint(), now.AddHours(-1));

        var bridge = TreasureHuntSeed.PublishedBridgeHunt;
        ExplorerBridgeAttemptAbandoned = bridge.StartAttempt(WellKnownUsers.Explorer, bridge.StartPoint(),
            new DateTime(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptAbandoned.AnswerQuestion(bridge, bridge.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 11, 30, 10, 5, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptAbandoned.Abandon();

        ExplorerBridgeAttemptCompletedInNinetyMinutes = bridge.StartAttempt(WellKnownUsers.Explorer, bridge.StartPoint(),
            new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 1, 10, 5, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 1, 10, 10, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 1, 10, 15, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 1, 10, 20, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[0].HiddenLocations[0].PointId, bridge.LocationChallenges[0].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 1, 10, 40, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[1].HiddenLocations[0].PointId, bridge.LocationChallenges[1].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 1, 11, 30, 0, DateTimeKind.Utc));

        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes = bridge.StartAttempt(WellKnownUsers.SecondExplorer,
            bridge.StartPoint(), new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[0].Id, [0],
            new DateTime(2026, 12, 2, 9, 3, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[1].Id, [0],
            new DateTime(2026, 12, 2, 9, 6, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[2].Id, [0],
            new DateTime(2026, 12, 2, 9, 9, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[3].Id, [0],
            new DateTime(2026, 12, 2, 9, 12, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[0].HiddenLocations[0].PointId, bridge.LocationChallenges[0].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 2, 9, 20, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[1].HiddenLocations[0].PointId, bridge.LocationChallenges[1].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 2, 9, 45, 0, DateTimeKind.Utc));

        var park = TreasureHuntSeed.PublishedParkHunt;
        ExplorerParkAttemptPastDeadline = park.StartAttempt(WellKnownUsers.Explorer, park.StartPoint(),
            new DateTime(2026, 12, 5, 9, 0, 0, DateTimeKind.Utc));
    }

    public static TreasureHuntAttempt[] All =>
    [
        ExplorerDanubeAttemptAtQuiz, ExplorerBridgeAttemptAbandoned, ExplorerBridgeAttemptCompletedInNinetyMinutes,
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes, ExplorerParkAttemptPastDeadline,
        SecondExplorerCastleAttemptAtLastChallenge, SecondExplorerLakeAttemptCompletedInFortyMinutes,
        ExplorerLakeAttemptCompletedInFiftyMinutes, ThirdExplorerLakeAttemptCompletedInSeventyMinutes,
        FourthExplorerLakeAttemptCompletedInNinetyMinutes, ExplorerVineyardAttemptCompletedInThirtyMinutes,
        SecondExplorerVineyardAttemptCompletedInSixtyMinutes
    ];
}
