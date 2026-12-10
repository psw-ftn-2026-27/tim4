using Games.Domain.PersonalGoals;

namespace Games.Application.Goals;

public sealed record GoalStatisticsDto(GoalType Type, int Fulfilled, int Expired, double FulfilledPercentage,
    double? AverageMinutesToFulfill);
