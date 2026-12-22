using Payment.Application.Refunds;

namespace Payment.Application.RefundAdministration;

public sealed record AdminRefundRequestDto(RefundRequestDto Request, Guid BuyerId, string? BuyerEmail,
    bool CanDecide, bool? TourStarted, string? ApprovalUnavailableReason);
