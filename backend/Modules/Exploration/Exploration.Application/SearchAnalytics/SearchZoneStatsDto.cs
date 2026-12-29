namespace Exploration.Application.SearchAnalytics;

public sealed record SearchZoneStatsDto(
    SearchZoneDto Zone,
    int SearchCount,
    double? AverageResultCount,
    bool IsUnderserved,
    int Level,
    ZoneCoverageDto? Coverage);
