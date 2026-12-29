namespace Exploration.Domain.LocationSearchRecords;

// The first tour published in the period that passes through the zone, and how many searches the
// zone had before and after it, within the period.
public sealed record ZoneCoverage(Guid TourId, DateTime PublishedAt, int SearchesBefore, int SearchesAfter);
