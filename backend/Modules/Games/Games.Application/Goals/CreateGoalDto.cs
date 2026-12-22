using Games.Domain.PersonalGoals;

namespace Games.Application.Goals;

public sealed record CreateGoalDto(GoalType Type, int Target, DateTimeOffset Deadline);
