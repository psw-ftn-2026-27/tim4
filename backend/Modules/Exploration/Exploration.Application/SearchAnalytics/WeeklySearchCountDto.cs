namespace Exploration.Application.SearchAnalytics;

public sealed record WeeklySearchCountDto(DateOnly WeekStart, int Count);
