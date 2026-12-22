using Games.Domain.TreasureHunts;

namespace Games.Application.TreasureHuntAuthoring;

public sealed record TreasureHuntDto(Guid Id, string Name, TreasureHuntStatus Status, int XpReward);
