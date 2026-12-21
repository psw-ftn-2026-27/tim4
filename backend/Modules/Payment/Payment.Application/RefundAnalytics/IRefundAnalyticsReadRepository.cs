using Payment.Domain.Refunds;

namespace Payment.Application.RefundAnalytics;

public interface IRefundAnalyticsReadRepository
{
    Task<List<RefundObservation>> GetSubmittedAsync(DateTime from, DateTime until);
    Task<List<RefundObservation>> GetRiskRequestsAsync(Guid buyerId, DateTime from, DateTime until);
    Task<List<RefundPurchaseObservation>> GetPaidItemsAsync(Guid buyerId, DateTime from, DateTime until);
}
