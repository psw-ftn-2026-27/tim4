using Identity.Contracts;
using Payment.Domain.Refunds;
using Shared.Domain.Exceptions;

namespace Payment.Application.RefundAnalytics;

public sealed class RefundAnalyticsQueries
{
    private readonly IRefundAnalyticsReadRepository _reads;
    private readonly RefundRiskAssessment _risk;
    private readonly IIdentityApi _identity;

    public RefundAnalyticsQueries(IRefundAnalyticsReadRepository reads, RefundRiskAssessment risk, IIdentityApi identity)
    {
        _reads = reads;
        _risk = risk;
        _identity = identity;
    }

    public async Task<RefundStatisticsDto> GetStatisticsAsync(DateOnly from, DateOnly to)
    {
        var period = new RefundStatisticsPeriod(from, to);
        var requests = await _reads.GetSubmittedAsync(period.FromUtc, period.UntilUtc);
        var result = RefundStatistics.Calculate(requests.Select(r => r.ToDomain()).ToList());
        return new RefundStatisticsDto(result.Total, result.Pending, result.Approved, result.Rejected,
            result.ReturnedEc, result.AverageProcessingHours);
    }

    public async Task<RefundRiskDto> GetRiskAsync(Guid buyerId)
    {
        var users = await _identity.GetExplorersByIdsAsync([buyerId]);
        var buyer = users.SingleOrDefault() ?? throw new NotFoundException("Kupac ne postoji.");
        var now = DateTime.UtcNow;
        var from = now.AddDays(-180);
        var purchases = await _reads.GetPaidItemsAsync(buyerId, from, now);
        var requests = await _reads.GetRiskRequestsAsync(buyerId, from, now);
        var result = _risk.Assess(buyerId, purchases.Select(p => p.ToDomain()).ToList(),
            requests.Select(r => r.ToDomain()).ToList(), now);
        return new RefundRiskDto(buyerId, buyer.Email, now, from, result.Score, result.Reliability,
            result.PaidItems, result.RequestedItems,
            result.Signals.Select(signal => new RefundRiskSignalDto(signal.Name, signal.Explanation, signal.Points)).ToList(),
            result.Timeline.Select(month => new RefundRiskMonthDto(month.Month, month.PaidItems, month.Requests,
                month.Approved, month.Rejected)).ToList(), result.Description);
    }
}
