using Exploration.Domain.KeyPointNarrations;

namespace Exploration.Application.NarrationAuthoring;

public sealed record NarrationTakeDto(
    Guid Id,
    NarrationSource Source,
    string AudioFileName,
    double DurationInSeconds,
    string Transcript,
    string? Voice,
    double? Speed,
    DateTime CreatedAt);
