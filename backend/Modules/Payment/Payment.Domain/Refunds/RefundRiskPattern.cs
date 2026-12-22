namespace Payment.Domain.Refunds;

public sealed record RefundRiskPattern(int PaidItems, int RequestedItems, int UnapprovedItems,
    int PersonalItems, int RepeatedRequests, int ApprovedItems, int PeerSupportedItems,
    bool ComparablePeriods, double RecentRate, double PreviousRate, bool OnlyOlderClaims);
