using Games.Domain.Experience;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class EarnedXpSeed
{
    public static readonly EarnedXp SecondExplorerLocationAward;
    public static readonly EarnedXp SecondExplorerQuizAward;
    public static readonly EarnedXp ExplorerSocialAward;
    public static readonly EarnedXp SecondExplorerSocialAward;
    public static readonly EarnedXp ExplorerBridgeHuntAward;
    public static readonly EarnedXp SecondExplorerBridgeHuntAward;

    static EarnedXpSeed()
    {
        var attempt = LocationChallengeAttemptSeed.SecondExplorerCompletedAttempt;
        SecondExplorerLocationAward = new EarnedXp(attempt.UserId, XpSource.Location,
            attempt.ChallengeId, attempt.AwardedXp, attempt.CompletedAt!.Value);

        var quizAttempt = QuizAttemptSeed.SecondExplorerSolvedMonasteriesAttempt;
        SecondExplorerQuizAward = new EarnedXp(quizAttempt.PlayerId, XpSource.Quiz, quizAttempt.QuizId,
            (int)Math.Round(quizAttempt.EarnedXp(), MidpointRounding.AwayFromZero), quizAttempt.CompletedAt!.Value);

        var run = SocialChallengeRunSeed.SolvedAllDayRun;
        ExplorerSocialAward = new EarnedXp(WellKnownUsers.Explorer, XpSource.Social,
            run.ChallengeId, run.AwardedXp, run.SolvedAt!.Value);
        SecondExplorerSocialAward = new EarnedXp(WellKnownUsers.SecondExplorer, XpSource.Social,
            run.ChallengeId, run.AwardedXp, run.SolvedAt!.Value);

        var bridge = TreasureHuntSeed.PublishedBridgeHunt;
        var explorerHuntAttempt = TreasureHuntAttemptSeed.ExplorerBridgeAttemptCompletedInNinetyMinutes;
        ExplorerBridgeHuntAward = new EarnedXp(explorerHuntAttempt.UserId, XpSource.TreasureHunt,
            explorerHuntAttempt.HuntId, bridge.XpReward, explorerHuntAttempt.CompletedAt!.Value);
        var secondExplorerHuntAttempt = TreasureHuntAttemptSeed.SecondExplorerBridgeAttemptCompletedInFortyFiveMinutes;
        SecondExplorerBridgeHuntAward = new EarnedXp(secondExplorerHuntAttempt.UserId, XpSource.TreasureHunt,
            secondExplorerHuntAttempt.HuntId, bridge.XpReward, secondExplorerHuntAttempt.CompletedAt!.Value);
    }

    public static EarnedXp[] All =>
        [SecondExplorerLocationAward, SecondExplorerQuizAward, ExplorerSocialAward, SecondExplorerSocialAward,
            ExplorerBridgeHuntAward, SecondExplorerBridgeHuntAward];
}
