using Exploration.Domain.Tours;

namespace Exploration.Application.KeyPointAuthoring;

// Name is null and IsAvailable false when Games no longer reports the challenge as active and near
// enough to the key point, because the name comes from that same search.
public sealed record KeyPointChallengeDto(ChallengeKind Kind, Guid ChallengeId, string? Name, bool IsAvailable);
