namespace Payment.Application.CustomerRefunds;

public sealed record RefundFormDto(Guid PurchaseId, Guid PurchaseItemId, Guid EntityId, string Name, long PaidAmount,
    DateTime PurchasedAt, DateTime RequestDeadline, bool CanRequest, string? UnavailableReason,
    bool PersonalCircumstancesAvailable, string? PersonalCircumstancesUnavailableReason);
