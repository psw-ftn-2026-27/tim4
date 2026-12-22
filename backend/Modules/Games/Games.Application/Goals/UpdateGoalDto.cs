namespace Games.Application.Goals;

public sealed record UpdateGoalDto(int Target, DateTimeOffset Deadline);
