namespace Exploration.Application.AvailabilityAuthoring;

// The reports are as in KeyPointAvailabilityDto.
public sealed record AlternativeAvailabilityDto(
    Guid Id,
    string Name,
    AvailabilityDto Availability,
    int ReportCount,
    DateTimeOffset? LastReportedAt);
