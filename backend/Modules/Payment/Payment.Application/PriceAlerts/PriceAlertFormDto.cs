namespace Payment.Application.PriceAlerts;

// UnavailableReason is shown instead of the form; the name and the price are empty for a product not on offer.
public sealed record PriceAlertFormDto(Guid EntityId, string? ProductName, long? CurrentPrice,
    ActivePriceAlertDto? ExistingAlert, string? UnavailableReason);
