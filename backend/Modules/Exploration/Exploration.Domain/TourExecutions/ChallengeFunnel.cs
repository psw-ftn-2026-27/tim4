namespace Exploration.Domain.TourExecutions;

// How the sessions of one tour got through its key points with a challenge, as ChallengeAnalytics
// counts it. Only key points with a bound challenge, in tour order.
public sealed record ChallengeFunnel(IReadOnlyList<ChallengeFunnelStep> Steps);

// One key point with a challenge in the funnel. UnlockRate is a share between 0 and 1, null when no
// counted session reached the key point. AverageMinutesToUnlock is a whole number, null when there is
// nothing to measure.
public sealed record ChallengeFunnelStep(
    Guid KeyPointId,
    string KeyPointName,
    int ReachedCount,
    int UnlockedCount,
    double? UnlockRate,
    int? AverageMinutesToUnlock,
    int AbandonedWhileLockedCount,
    bool IsHardest);
