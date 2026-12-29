namespace Exploration.Application.SearchAnalytics;

public sealed record ZoneCoverageDto(
    Guid TourId,
    string TourName,
    DateTime PublishedAt,
    int SearchesBefore,
    int SearchesAfter);
