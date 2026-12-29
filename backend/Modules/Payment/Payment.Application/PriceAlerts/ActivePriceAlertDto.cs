namespace Payment.Application.PriceAlerts;

public sealed record ActivePriceAlertDto(Guid Id, Guid ProductId, long TargetPrice);
