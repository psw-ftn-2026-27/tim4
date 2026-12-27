using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

// One session in the history. CanResume is true only for an abandoned session the tourist may resume now.
public sealed record PastExecutionDto(
    Guid ExecutionId,
    Guid TourId,
    string TourName,
    TourExecutionStatus Status,
    DateTime StartedAt,
    int DurationInMinutes,
    int ReachedPercent,
    double WalkedKm,
    bool CanResume);
