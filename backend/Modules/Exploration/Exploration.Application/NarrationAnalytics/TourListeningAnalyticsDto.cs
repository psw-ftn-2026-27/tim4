namespace Exploration.Application.NarrationAnalytics;

// Rates and shares are between 0 and 1, and null while there is nothing to count.
public sealed record TourListeningAnalyticsDto(
    Guid TourId,
    string TourName,
    List<KeyPointListeningAnalyticsDto> KeyPoints,
    double? AuthorVoiceCompletionRate,
    double? GeneratedCompletionRate,
    Guid? WeakestKeyPointId);
