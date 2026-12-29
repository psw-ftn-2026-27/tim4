using Exploration.Domain.Tours;

namespace Exploration.Application.TourPlanning;

// The departure is the tourist's local time with its offset.
public sealed record TourPlanRequestDto(DateTimeOffset Departure, TransportMode Transport);
