namespace Exploration.Application.TourPlanning;

// The last report of another tourist, on the day of the departure, that a place of the plan is closed.
// PlaceId is what the plan and the start of the tour take to leave the place out.
public sealed record PlaceReportDto(Guid PlaceId, string PlaceName, DateTimeOffset ReportedAt);
