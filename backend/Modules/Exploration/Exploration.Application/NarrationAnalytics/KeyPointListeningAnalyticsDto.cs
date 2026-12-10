using Exploration.Domain.KeyPointNarrations;

namespace Exploration.Application.NarrationAnalytics;

// The active take's audio comes along so the client can draw its waveform under the heatmap.
public sealed record KeyPointListeningAnalyticsDto(
    Guid KeyPointId,
    string KeyPointName,
    NarrationSource Source,
    string AudioFileName,
    double DurationInSeconds,
    int ReachedCount,
    int PlayCount,
    double? CompletionRate,
    double? AverageListenedShare,
    double? AverageStopSecond,
    int ReplayCount,
    List<int> StopHeatmap);
