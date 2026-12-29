namespace Exploration.Domain.TourExecutions;

// The history of a tourist's sessions, as ExecutionHistory counts it, the latest session first. Percents
// are whole numbers. The average duration is null when no session is completed.
public sealed record ExecutionHistorySummary(
    IReadOnlyList<PastExecution> Executions,
    int CompletedCount,
    int AbandonedCount,
    int CompletionPercent,
    double WalkedKm,
    int? AverageCompletedMinutes,
    IReadOnlyList<string> FavoriteTags);

// One session of the tourist. ReachedPercent tells how much of the tour's key points it reached.
public sealed record PastExecution(
    Guid ExecutionId,
    Guid TourId,
    string TourName,
    TourExecutionStatus Status,
    DateTime StartedAt,
    int DurationInMinutes,
    int ReachedPercent,
    double WalkedKm);
