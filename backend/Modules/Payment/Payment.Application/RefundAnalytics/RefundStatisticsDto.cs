namespace Payment.Application.RefundAnalytics;

public sealed record RefundStatisticsDto(int Total, int Pending, int Approved, int Rejected,
    long ReturnedEc, double? AverageProcessingHours);
