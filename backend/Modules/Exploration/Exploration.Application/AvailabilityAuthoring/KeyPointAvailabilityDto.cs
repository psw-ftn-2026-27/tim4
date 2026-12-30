namespace Exploration.Application.AvailabilityAuthoring;

// The alternatives are in order of priority. ReportCount and LastReportedAt tell how many tourists' sessions
// recently reported the place as closed and when the last one did; there are none while it is temporarily closed.
public sealed record KeyPointAvailabilityDto(
    Guid Id,
    string Name,
    bool IsSecondary,
    AvailabilityDto Availability,
    List<AlternativeAvailabilityDto> Alternatives,
    int ReportCount,
    DateTimeOffset? LastReportedAt);
