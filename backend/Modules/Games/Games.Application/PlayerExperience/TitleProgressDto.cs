using Games.Domain.Experience;

namespace Games.Application.PlayerExperience;

public sealed record TitleProgressDto(int TotalXp, PlayerTitle CurrentTitle, int CurrentTitleXp,
    PlayerTitle? NextTitle, int? NextTitleXp, List<ReachedTitleDto> History, List<TitleThresholdDto> Thresholds);

public sealed record TitleThresholdDto(PlayerTitle Title, int RequiredXp);

public sealed record ReachedTitleDto(PlayerTitle Title, DateTime ReachedAt);
