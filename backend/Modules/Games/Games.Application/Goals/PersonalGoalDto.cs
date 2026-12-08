using Games.Domain.PersonalGoals;

namespace Games.Application.Goals;

public sealed record PersonalGoalDto(Guid Id, GoalType Type, GoalStatus Status, int Target, int Progress,
    DateTime CreatedAt, DateTime Deadline, DateTime? FulfilledAt);
