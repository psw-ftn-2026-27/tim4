namespace Games.Application.PlayerExperience;

public sealed record BadgeDto(Guid Id, string Name, string ImageUrl, int Place, Guid HuntId, string HuntName,
    DateTime AwardedAt);
