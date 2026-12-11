using Exploration.Domain.KeyPointNarrations;

namespace Exploration.Application.NarrationAuthoring;

public sealed record NarrationTakeDto(
    Guid Id,
    NarrationSource Source,
    string AudioFileName,
    // The whole recording; the trim, when set, is the part tourists hear.
    double DurationInSeconds,
    double? TrimStartInSeconds,
    double? TrimEndInSeconds,
    string Transcript,
    string? Voice,
    double? Speed,
    DateTime CreatedAt);
