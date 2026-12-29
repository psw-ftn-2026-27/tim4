using Exploration.Application.LocationSearchRecords;
using Exploration.Application.Tours;
using Exploration.Domain.LocationSearchRecords;

namespace Exploration.Application.SearchAnalytics;

public sealed class SearchAnalyticsQueries
{
    private readonly ILocationSearchRecordRepository _searchRepository;
    private readonly ITourRepository _tourRepository;
    private readonly SearchZoneAnalytics _zoneAnalytics;

    public SearchAnalyticsQueries(ILocationSearchRecordRepository searchRepository, ITourRepository tourRepository,
        SearchZoneAnalytics zoneAnalytics)
    {
        _searchRepository = searchRepository;
        _tourRepository = tourRepository;
        _zoneAnalytics = zoneAnalytics;
    }

    // The figures are computed by the domain, so the searches are loaded as aggregates. Every search
    // in the area and the period is loaded at once; a very busy area would need the figures kept as
    // the searches are recorded instead.
    public async Task<SearchAreaAnalyticsDto> GetAreaAsync(double south, double west, double north, double east,
        DateOnly from, DateOnly to)
    {
        var area = new SearchArea(south, west, north, east);
        var period = new SearchPeriod(from, to);
        var searches = await _searchRepository.GetInAsync(area.ExpandedToWholeZones(), period);
        var tours = await _tourRepository.GetPublishedInAsync(period);

        var stats = _zoneAnalytics.Analyze(searches, area, period, tours);

        var tourNames = tours.ToDictionary(tour => tour.Id, tour => tour.Name);
        var zones = stats.Zones
            .Select(zone => new SearchZoneStatsDto(
                ToDto(zone.Zone),
                zone.SearchCount,
                zone.AverageResultCount,
                zone.IsUnderserved,
                zone.Level,
                zone.Coverage is null
                    ? null
                    : new ZoneCoverageDto(zone.Coverage.TourId, tourNames[zone.Coverage.TourId],
                        zone.Coverage.PublishedAt, zone.Coverage.SearchesBefore, zone.Coverage.SearchesAfter)))
            .ToList();
        return new SearchAreaAnalyticsDto(
            stats.SearchCount,
            stats.AverageResultCount,
            stats.TopDifficulties.Select(usage => new DifficultyUsageDto(usage.Difficulty, usage.Count)).ToList(),
            stats.TopTags.Select(usage => new TagUsageDto(usage.Tag, usage.Count)).ToList(),
            stats.TopPriceRanges.Select(usage => new PriceRangeUsageDto(usage.PriceFrom, usage.PriceTo, usage.Count)).ToList(),
            zones);
    }

    public async Task<SearchZoneDetailsDto> GetZoneAsync(int row, int column, DateOnly from, DateOnly to)
    {
        var zone = new SearchZone(row, column);
        var period = new SearchPeriod(from, to);
        var searches = await _searchRepository.GetInAsync(SearchArea.Of(zone), period);

        var details = _zoneAnalytics.Describe(searches, zone, period);

        return new SearchZoneDetailsDto(
            ToDto(details.Zone),
            details.SearchCount,
            details.AverageResultCount,
            details.TopTags.Select(usage => new TagUsageDto(usage.Tag, usage.Count)).ToList(),
            details.TopDifficulties.Select(usage => new DifficultyUsageDto(usage.Difficulty, usage.Count)).ToList(),
            details.WeeklyTrend.Select(week => new WeeklySearchCountDto(week.WeekStart, week.Count)).ToList());
    }

    private static SearchZoneDto ToDto(SearchZone zone) =>
        new(zone.Row, zone.Column, zone.South, zone.West, zone.North, zone.East,
            zone.Center.Latitude, zone.Center.Longitude);
}
