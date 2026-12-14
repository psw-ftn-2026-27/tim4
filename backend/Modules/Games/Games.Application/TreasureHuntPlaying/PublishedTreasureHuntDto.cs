namespace Games.Application.TreasureHuntPlaying;

// Price is null for a free hunt, which has no product in the Payment module.
public sealed record PublishedTreasureHuntDto(
    Guid Id, string Name, string Description, int XpReward, int ChallengeCount, long? Price, bool IsPurchased);
