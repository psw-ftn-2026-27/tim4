namespace Exploration.Application.SearchAnalytics;

public sealed record SearchAreaAnalyticsDto(
    int SearchCount,
    double? AverageResultCount,
    List<DifficultyUsageDto> TopDifficulties,
    List<TagUsageDto> TopTags,
    List<PriceRangeUsageDto> TopPriceRanges,
    List<SearchZoneStatsDto> Zones);
