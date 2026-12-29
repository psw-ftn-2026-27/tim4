namespace Exploration.Application.AvailabilityAuthoring;

public sealed record OpeningHoursDto(DayOfWeek Day, TimeOnly Start, TimeOnly End);
