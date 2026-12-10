using Exploration.Domain.Tours;

namespace Exploration.Application.KeyPointAuthoring;

public sealed record AttachChallengeDto(ChallengeKind Kind, Guid ChallengeId);
