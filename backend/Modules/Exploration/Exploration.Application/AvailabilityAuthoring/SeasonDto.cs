namespace Exploration.Application.AvailabilityAuthoring;

// Repeats every year; a season whose start is later in the year than its end runs over New Year.
public sealed record SeasonDto(int StartMonth, int StartDay, int EndMonth, int EndDay);
