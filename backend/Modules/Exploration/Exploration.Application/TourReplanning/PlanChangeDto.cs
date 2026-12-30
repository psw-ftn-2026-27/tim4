namespace Exploration.Application.TourReplanning;

// PlaceIds are the places from the notice the tourist answered. Moment is as in ReportClosedDto.
public sealed record PlanChangeDto(List<Guid> PlaceIds, DateTimeOffset Moment);
