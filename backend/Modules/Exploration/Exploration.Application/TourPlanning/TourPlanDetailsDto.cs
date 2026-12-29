using Exploration.Domain.Tours;

namespace Exploration.Application.TourPlanning;

// The departure and the arrivals are the tourist's local time, without an offset.
public sealed record TourPlanDetailsDto(
    DateTime Departure,
    TransportMode Transport,
    int DurationInMinutes,
    List<string> MissingKeyPointNames,
    List<PlannedStopDto> Stops);
