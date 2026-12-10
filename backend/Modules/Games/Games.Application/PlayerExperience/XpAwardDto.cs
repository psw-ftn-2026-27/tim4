using Games.Domain.Experience;

namespace Games.Application.PlayerExperience;

public sealed record XpAwardDto(Guid Id, XpSource Source, Guid SourceId, int Xp, DateTime EarnedAt,
    string? SourceName);
