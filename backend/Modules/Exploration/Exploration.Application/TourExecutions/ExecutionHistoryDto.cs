namespace Exploration.Application.TourExecutions;

// The tourist's sessions, the latest first, with the statistics over all of them. Percents are whole
// numbers; AverageCompletedMinutes is null when no session is completed.
public sealed record ExecutionHistoryDto(
    List<PastExecutionDto> Executions,
    int CompletedCount,
    int AbandonedCount,
    int CompletionPercent,
    double WalkedKm,
    int? AverageCompletedMinutes,
    List<string> FavoriteTags);
