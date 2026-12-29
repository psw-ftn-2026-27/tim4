namespace Exploration.Application.AvailabilityAuthoring;

// No seasons and no opening hours mean that the place is always open, unless it is temporarily closed.
public sealed record AvailabilityDto(List<SeasonDto> Seasons, List<OpeningHoursDto> OpeningHours, bool IsTemporarilyClosed);
