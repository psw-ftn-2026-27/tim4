namespace Exploration.Application.TourReplanning;

// PlaceId is the next place of the plan: the key point, or the alternative that replaces it. Moment is the
// tourist's local time with its offset; only the offset is used, because the server has its own clock.
public sealed record ReportClosedDto(Guid PlaceId, DateTimeOffset Moment);
