using Exploration.Application.Tours;

namespace Exploration.Application.TourAuthoring;

// A tour as its author sees it. HasReportedPlaces is true when a tourist has recently reported a closed place
// that the author has not closed; only the author sees it, so it is not in TourDto.
public sealed record AuthoredTourDto(TourDto Tour, bool HasReportedPlaces);
