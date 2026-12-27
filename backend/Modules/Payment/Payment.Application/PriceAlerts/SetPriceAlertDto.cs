namespace Payment.Application.PriceAlerts;

public sealed record SetPriceAlertDto(Guid EntityId, long TargetPrice);
