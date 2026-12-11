namespace Exploration.Domain.TourExecutions;

// What a tourist found across all their sessions, as DetailFindingOverview counts it. Percents are
// whole numbers. The average time, the tour with most missed details and the last find are null
// when there is nothing to show.
public sealed record FindingSummary(
    int VisitedTourCount,
    int FoundCount,
    int DetailCount,
    int FoundPercent,
    IReadOnlyList<TourFinding> Tours,
    int? AverageMinutesToFind,
    MostMissedTour? MostMissedTour,
    LastFind? LastFind);

// How much of one tour the tourist found, in the session counted for that tour.
public sealed record TourFinding(
    Guid TourId,
    string TourName,
    Guid ExecutionId,
    int FoundCount,
    int DetailCount,
    int FoundPercent);

// The completed tour in which the tourist left the most details unfound.
public sealed record MostMissedTour(Guid TourId, string TourName, Guid ExecutionId, int MissedCount);

// The detail the tourist found most recently.
public sealed record LastFind(string DetailName, string TourName, DateTime FoundAt);
