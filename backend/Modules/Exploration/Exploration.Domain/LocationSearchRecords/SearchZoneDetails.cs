namespace Exploration.Domain.LocationSearchRecords;

public sealed record SearchZoneDetails(
    SearchZone Zone,
    int SearchCount,
    double? AverageResultCount,
    IReadOnlyList<TagUsage> TopTags,
    IReadOnlyList<DifficultyUsage> TopDifficulties,
    // One entry per week of the period, from the Monday of its first week, weeks without a search included.
    IReadOnlyList<WeeklySearchCount> WeeklyTrend);
