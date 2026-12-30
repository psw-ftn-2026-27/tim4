using Exploration.Domain.Tours;

namespace Exploration.Application.TourPlanning;

// The departure and the arrivals are the tourist's local time, without an offset. Reports holds
// the places of the plan that other tourists reported as closed on the day of the departure.
public sealed record TourPlanDetailsDto(
    DateTime Departure,
    TransportMode Transport,
    int DurationInMinutes,
    List<PlannedStopDto> Stops,
    List<PlaceReportDto> Reports);
