namespace Exploration.Application.TourExecutions;

// The reached key point whose story the tourist wants to unlock.
public sealed record UnlockStoryDto(Guid KeyPointId);
