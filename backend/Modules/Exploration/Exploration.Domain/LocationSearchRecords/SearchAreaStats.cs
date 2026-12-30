namespace Exploration.Domain.LocationSearchRecords;

public sealed record SearchAreaStats(
    int SearchCount,
    // Null while there is no search.
    double? AverageResultCount,
    IReadOnlyList<DifficultyUsage> TopDifficulties,
    IReadOnlyList<TagUsage> TopTags,
    IReadOnlyList<PriceRangeUsage> TopPriceRanges,
    // Only the zones that are underserved or covered, the ones the map marks.
    IReadOnlyList<SearchZoneStats> Zones);
