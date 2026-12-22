namespace Payment.Application.RefundAnalytics;

public sealed record RefundRiskDto(Guid BuyerId, string? BuyerEmail, DateTime EvaluatedAt, DateTime From,
    int? Score, string Reliability, int PaidItems, int RequestedItems,
    IReadOnlyList<RefundRiskSignalDto> Signals, IReadOnlyList<RefundRiskMonthDto> Timeline, string Description);
public sealed record RefundRiskSignalDto(string Name, string Explanation, double Points);
public sealed record RefundRiskMonthDto(DateTime Month, int PaidItems, int Requests, int Approved, int Rejected);
