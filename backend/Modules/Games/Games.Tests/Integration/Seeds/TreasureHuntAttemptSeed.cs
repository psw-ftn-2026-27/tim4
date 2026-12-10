using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class TreasureHuntAttemptSeed
{
    public static readonly TreasureHuntAttempt ExplorerDanubeAttemptAtQuiz;
    public static readonly TreasureHuntAttempt ExplorerBridgeAttemptCompletedInNinetyMinutes;
    public static readonly TreasureHuntAttempt SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes;
    public static readonly TreasureHuntAttempt SecondExplorerCastleAttemptAtLastChallenge =
        TreasureHuntSeed.SecondExplorerCastleAttemptAtLastChallenge;

    static TreasureHuntAttemptSeed()
    {
        var danube = TreasureHuntSeed.PublishedDanubeHunt;
        ExplorerDanubeAttemptAtQuiz = danube.StartAttempt(WellKnownUsers.Explorer, danube.StartPoint(),
            new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc));

        var bridge = TreasureHuntSeed.PublishedBridgeHunt;
        ExplorerBridgeAttemptCompletedInNinetyMinutes = bridge.StartAttempt(WellKnownUsers.Explorer, bridge.StartPoint(),
            new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[0].Id, [0]);
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[1].Id, [0]);
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[2].Id, [0]);
        ExplorerBridgeAttemptCompletedInNinetyMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[3].Id, [0]);
        ExplorerBridgeAttemptCompletedInNinetyMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[0].HiddenLocations[0].PointId, bridge.LocationChallenges[0].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 1, 10, 40, 0, DateTimeKind.Utc));
        ExplorerBridgeAttemptCompletedInNinetyMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[1].HiddenLocations[0].PointId, bridge.LocationChallenges[1].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 1, 11, 30, 0, DateTimeKind.Utc));

        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes = bridge.StartAttempt(WellKnownUsers.SecondExplorer,
            bridge.StartPoint(), new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[0].Id, [0]);
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[1].Id, [0]);
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[2].Id, [0]);
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.AnswerQuestion(bridge, bridge.Quiz.Questions[3].Id, [0]);
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[0].HiddenLocations[0].PointId, bridge.LocationChallenges[0].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 2, 9, 20, 0, DateTimeKind.Utc));
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes.CheckLocation(bridge,
            bridge.LocationChallenges[1].HiddenLocations[0].PointId, bridge.LocationChallenges[1].HiddenLocations[0].Location(),
            new DateTime(2026, 12, 2, 9, 45, 0, DateTimeKind.Utc));
    }

    public static TreasureHuntAttempt[] All =>
    [
        ExplorerDanubeAttemptAtQuiz, ExplorerBridgeAttemptCompletedInNinetyMinutes,
        SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes, SecondExplorerCastleAttemptAtLastChallenge
    ];
}
