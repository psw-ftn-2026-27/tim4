using Games.Domain.TreasureHunts;

namespace Games.Application.TreasureHuntLifecycle;

public sealed record PublishTreasureHuntDto(HuntPricingType? PricingType, long? PricingAmount);
