using Exploration.Domain.Tours;

namespace Exploration.Domain.LocationSearchRecords;

// The author's view of where tourists search for tours and find few of them. It needs the searches
// and the published tours together, so it lives here and not in one of the two aggregates.
public sealed class SearchZoneAnalytics
{
    public const int MinimumSearchesForUnderserved = 10;
    // A zone is underserved when its searches found fewer tours than this on average.
    public const double UnderservedAverageResults = 3;
    public const int TopCount = 5;

    // The lowest number of searches of levels 2, 3 and 4; below the first is level 1.
    private static readonly int[] LevelThresholds = [10, 20, 40];

    // The totals and the filters count the searches in the area. A zone on the edge of the area is
    // counted whole, with its searches outside the area too, so that it shows the same numbers as its
    // details and does not fall under the threshold because of where the author drew the area. So
    // searches must hold every search in the zones the area touches (SearchArea.ExpandedToWholeZones);
    // those and the tours outside the area or the period are skipped here.
    public SearchAreaStats Analyze(IReadOnlyList<LocationSearchRecord> searches, SearchArea area,
        SearchPeriod period, IReadOnlyList<Tour> publishedTours)
    {
        var inPeriod = searches.Where(search => period.Contains(search.SearchedAt)).ToList();
        var inArea = inPeriod.Where(search => area.Contains(search.Center)).ToList();
        var tours = publishedTours
            .Where(tour => tour.PublishedAt is not null && period.Contains(tour.PublishedAt.Value))
            .ToList();

        // Only a zone someone searched in can be underserved, and a covered zone without searches
        // says nothing about the tour, so the zones come from the searches.
        var zones = inArea
            .Select(search => SearchZone.Containing(search.Center))
            .Distinct()
            .Select(zone => AnalyzeZone(zone, inPeriod, tours))
            .Where(stats => stats.IsUnderserved || stats.Coverage is not null)
            .OrderByDescending(stats => stats.SearchCount)
            .ThenBy(stats => stats.Zone.Row)
            .ThenBy(stats => stats.Zone.Column)
            .ToList();

        return new SearchAreaStats(
            inArea.Count,
            AverageResults(inArea),
            TopDifficulties(inArea),
            TopTags(inArea),
            TopPriceRanges(inArea),
            zones);
    }

    public SearchZoneDetails Describe(IReadOnlyList<LocationSearchRecord> searches, SearchZone zone,
        SearchPeriod period)
    {
        var inZone = searches
            .Where(search => zone.Contains(search.Center) && period.Contains(search.SearchedAt))
            .ToList();

        return new SearchZoneDetails(
            zone,
            inZone.Count,
            AverageResults(inZone),
            TopTags(inZone),
            TopDifficulties(inZone),
            WeeklyTrend(inZone, period));
    }

    public static int LevelOf(int searchCount) => 1 + LevelThresholds.Count(threshold => searchCount >= threshold);

    private static SearchZoneStats AnalyzeZone(SearchZone zone, List<LocationSearchRecord> searches, List<Tour> tours)
    {
        var inZone = searches.Where(search => zone.Contains(search.Center)).ToList();
        var average = AverageResults(inZone);
        var isUnderserved = inZone.Count >= MinimumSearchesForUnderserved && average < UnderservedAverageResults;

        // The first tour is the one that changed the zone; later tours only add to it.
        var covering = tours
            .Where(tour => ZonesOf(tour).Contains(zone))
            .OrderBy(tour => tour.PublishedAt)
            .FirstOrDefault();
        ZoneCoverage? coverage = null;
        if (covering is not null)
        {
            var publishedAt = covering.PublishedAt!.Value;
            coverage = new ZoneCoverage(
                covering.Id,
                publishedAt,
                inZone.Count(search => search.SearchedAt < publishedAt),
                inZone.Count(search => search.SearchedAt >= publishedAt));
        }

        return new SearchZoneStats(zone, inZone.Count, average, isUnderserved, LevelOf(inZone.Count), coverage);
    }

    // A tour passes through the zones of its key points and through the zone it was created from.
    private static IEnumerable<SearchZone> ZonesOf(Tour tour)
    {
        var zones = tour.KeyPoints.Select(keyPoint => SearchZone.Containing(keyPoint.Location));
        return tour.SourceZone is null ? zones : zones.Append(tour.SourceZone);
    }

    private static double? AverageResults(List<LocationSearchRecord> searches) =>
        searches.Count == 0 ? null : searches.Average(search => search.ResultCount);

    // A search may ask for several difficulties, and each of them counts once.
    private static List<DifficultyUsage> TopDifficulties(List<LocationSearchRecord> searches) =>
        searches
            .SelectMany(search => search.Criteria.Difficulties.Distinct())
            .GroupBy(difficulty => difficulty)
            .Select(group => new DifficultyUsage(group.Key, group.Count()))
            .OrderByDescending(usage => usage.Count)
            .ThenBy(usage => usage.Difficulty)
            .Take(TopCount)
            .ToList();

    // Tags are compared without regard to letter case, and shown as the most common spelling.
    private static List<TagUsage> TopTags(List<LocationSearchRecord> searches) =>
        searches
            .SelectMany(search => search.Criteria.Tags.Distinct(StringComparer.OrdinalIgnoreCase))
            .GroupBy(tag => tag.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new TagUsage(
                group.GroupBy(tag => tag.Trim()).OrderByDescending(spelling => spelling.Count()).First().Key,
                group.Count()))
            .OrderByDescending(usage => usage.Count)
            .ThenBy(usage => usage.Tag, StringComparer.Ordinal)
            .Take(TopCount)
            .ToList();

    // Only the searches that limited the price count.
    private static List<PriceRangeUsage> TopPriceRanges(List<LocationSearchRecord> searches) =>
        searches
            .Where(search => search.Criteria.PriceFrom is not null || search.Criteria.PriceTo is not null)
            .GroupBy(search => (search.Criteria.PriceFrom, search.Criteria.PriceTo))
            .Select(group => new PriceRangeUsage(group.Key.PriceFrom, group.Key.PriceTo, group.Count()))
            .OrderByDescending(usage => usage.Count)
            .ThenBy(usage => usage.PriceFrom ?? 0)
            .ThenBy(usage => usage.PriceTo ?? long.MaxValue)
            .Take(TopCount)
            .ToList();

    private static List<WeeklySearchCount> WeeklyTrend(List<LocationSearchRecord> searches, SearchPeriod period)
    {
        // DayOfWeek counts from Sunday, and a week starts on Monday.
        var firstMonday = period.From.AddDays(-(((int)period.From.DayOfWeek + 6) % 7));
        var weeks = new List<WeeklySearchCount>();
        for (var weekStart = firstMonday; weekStart <= period.To; weekStart = weekStart.AddDays(7))
        {
            var start = weekStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var end = start.AddDays(7);
            weeks.Add(new WeeklySearchCount(weekStart,
                searches.Count(search => search.SearchedAt >= start && search.SearchedAt < end)));
        }
        return weeks;
    }
}
