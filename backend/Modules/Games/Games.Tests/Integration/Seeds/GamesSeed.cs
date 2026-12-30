namespace Games.Tests.Integration.Seeds;

internal static class GamesSeed
{
    public static object[] All =>
    [
        .. QuizSeed.All, .. QuizAttemptSeed.All,
        .. SocialChallengeSeed.All, .. SocialChallengeRunSeed.All,
        .. LocationChallengeSeed.All, .. LocationChallengeAttemptSeed.All, .. EarnedXpSeed.All, .. PersonalGoalSeed.All,
        .. TreasureHuntSeed.All, .. TreasureHuntAttemptSeed.All, .. BadgeSeed.All, .. DistrictSeed.All,
        .. DistrictParticipantSeed.All, .. DuelSeed.All
    ];
}
