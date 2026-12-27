using Payment.Domain.PriceHistory;

namespace Payment.Application.PriceAlerts;

public sealed record PriceHistoryPointDto(DateTime RecordedAt, long RegularPrice, long EffectivePrice,
    int? DiscountPercent, PriceChangeReason Reason);
