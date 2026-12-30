using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

// One of the tourist's sessions, in any status. PlannedKeyPoints holds every key point in tour order.
// WalkedPath holds the recorded positions in parts, a new part after every pause; it is empty for a
// session without a recorded path. LeftOutKeyPoints holds the key points the plan dropped, in tour order.
public sealed record TourExecutionDto(
    Guid ExecutionId,
    string TourName,
    TourExecutionStatus Status,
    List<ReachedKeyPointDto> ReachedKeyPoints,
    DateTime StartedAt,
    int DurationInMinutes,
    double WalkedKm,
    List<PlannedKeyPointDto> PlannedKeyPoints,
    List<List<LocationDto>> WalkedPath,
    List<LeftOutKeyPointDto> LeftOutKeyPoints);
