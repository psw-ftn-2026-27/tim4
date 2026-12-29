namespace Payment.Application.PriceAlerts;

// Difference is how much the current price is above the target price.
public sealed record PriceAlertDto(Guid Id, Guid EntityId, string ProductName, long CurrentPrice, long TargetPrice,
    long Difference, List<PriceHistoryPointDto> History, List<DiscountPeriodDto> DiscountPeriods);
