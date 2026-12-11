using Exploration.Domain.KeyPointNarrations;

namespace Exploration.Application.NarrationAnalytics;

// The active take's audio comes along so the client can draw its waveform under the heatmap.
public sealed record KeyPointListeningAnalyticsDto(
    Guid KeyPointId,
    string KeyPointName,
    NarrationSource Source,
    string AudioFileName,
    // The part tourists hear, which the heatmap divides; for a trimmed take, shorter than the recording.
    double DurationInSeconds,
    // Where that part lies in the recording, so the heatmap can be drawn under it; null for a whole take.
    double? TrimStartInSeconds,
    double? TrimEndInSeconds,
    int ReachedCount,
    int PlayCount,
    double? CompletionRate,
    double? AverageListenedShare,
    double? AverageStopSecond,
    int ReplayCount,
    List<int> StopHeatmap);
