namespace Exploration.Application.TourAuthoring;

// The challenge analytics of an author's published tour: its key points with a challenge, in tour order.
public sealed record ChallengeFunnelDto(
    Guid TourId,
    string TourName,
    List<ChallengeFunnelStepDto> Steps);

// UnlockRate is a share between 0 and 1, null when no counted session reached the key point.
// AverageMinutesToUnlock is a whole number, null when there is nothing to measure.
public sealed record ChallengeFunnelStepDto(
    Guid KeyPointId,
    string KeyPointName,
    int ReachedCount,
    int UnlockedCount,
    double? UnlockRate,
    int? AverageMinutesToUnlock,
    int AbandonedWhileLockedCount,
    bool IsHardest);
