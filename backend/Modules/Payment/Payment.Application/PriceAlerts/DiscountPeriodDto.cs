namespace Payment.Application.PriceAlerts;

public sealed record DiscountPeriodDto(DateOnly FirstDay, DateOnly LastDay);
