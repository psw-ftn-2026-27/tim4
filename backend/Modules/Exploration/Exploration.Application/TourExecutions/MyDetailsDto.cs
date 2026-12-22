namespace Exploration.Application.TourExecutions;

// The overview of what the tourist found across all their sessions. Percents are whole numbers;
// AverageMinutesToFind, MostMissedTour and LastFind are null when there is nothing to show.
public sealed record MyDetailsDto(
    int VisitedTourCount,
    int FoundCount,
    int DetailCount,
    int FoundPercent,
    List<TourFindingDto> Tours,
    int? AverageMinutesToFind,
    MostMissedTourDto? MostMissedTour,
    LastFindDto? LastFind);
