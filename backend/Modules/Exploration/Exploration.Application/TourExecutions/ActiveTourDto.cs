namespace Exploration.Application.TourExecutions;

// The tourist's session in progress. KeyPoints holds only the key points the tourist visits, without those the
// plan dropped, so ReachedKeyPointCount and KeyPoints.Count make the progress. Plan is null for a session
// started before plans existed. Warnings is empty when the tourist's moment was not given.
public sealed record ActiveTourDto(
    Guid ExecutionId,
    Guid TourId,
    string TourName,
    List<ActiveKeyPointDto> KeyPoints,
    Guid NextKeyPointId,
    int ReachedKeyPointCount,
    List<ReachedKeyPointDto> ReachedKeyPoints,
    ActivePlanDto? Plan,
    List<PlanWarningDto> Warnings);
