using Exploration.Domain.Tours;

namespace Exploration.Application.KeyPointAuthoring;

public sealed record ChallengeSuggestionDto(ChallengeKind Kind, Guid ChallengeId, string Name, double DistanceInMeters);
