namespace Exploration.Application.SearchAnalytics;

public sealed record SearchZoneDetailsDto(
    SearchZoneDto Zone,
    int SearchCount,
    double? AverageResultCount,
    List<TagUsageDto> TopTags,
    List<DifficultyUsageDto> TopDifficulties,
    List<WeeklySearchCountDto> WeeklyTrend);
