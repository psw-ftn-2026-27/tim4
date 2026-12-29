namespace Exploration.Application.AvailabilityAuthoring;

// The alternatives are in order of priority.
public sealed record KeyPointAvailabilityDto(
    Guid Id,
    string Name,
    bool IsSecondary,
    AvailabilityDto Availability,
    List<AlternativeAvailabilityDto> Alternatives);
