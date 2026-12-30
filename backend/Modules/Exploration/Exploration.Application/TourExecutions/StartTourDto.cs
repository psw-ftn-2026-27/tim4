using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecutions;

// Latitude and Longitude are the tourist's position as the client has it; the server does not
// read the stored position. Transport is required for a new session; a session in progress is continued by
// its own plan. Moment is the tourist's local time with its offset; only the offset is used, because the
// server has its own clock. OmittedPlaceIds are the places other tourists reported as closed that the tourist
// left out of the plan, and KeptPlaceIds those they decided to visit anyway.
public sealed record StartTourDto(
    Guid TourId,
    double Latitude,
    double Longitude,
    TransportMode? Transport,
    DateTimeOffset Moment,
    List<Guid>? OmittedPlaceIds,
    List<Guid>? KeptPlaceIds);
