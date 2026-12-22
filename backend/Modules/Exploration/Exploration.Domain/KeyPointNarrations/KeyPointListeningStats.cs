namespace Exploration.Domain.KeyPointNarrations;

// How tourists listened to the story of one key point. A rate or average is null while nobody has
// played the story, because there is nothing to average yet.
public sealed record KeyPointListeningStats(
    Guid KeyPointId,
    // Sessions that reached the key point, whether or not they played its story.
    int ReachedCount,
    // Every playback, replays included.
    int PlayCount,
    // Out of the sessions that played the story.
    double? CompletionRate,
    double? AverageListenedShare,
    // Over the listenings that stopped before the end.
    double? AverageStopSecond,
    int ReplayCount,
    // Where the listenings that stopped before the end stopped, in equal parts of the take's length.
    IReadOnlyList<int> StopHeatmap);
