
namespace Payment.Application.RefundAnalytics;

public interface IRefundAnalyticsReadRepository
{
    Task<List<RefundObservationDto>> GetSubmittedAsync(DateTime from, DateTime until);
    Task<List<RefundObservationDto>> GetRiskRequestsAsync(Guid buyerId, DateTime from, DateTime until);
    Task<List<RefundPurchaseObservationDto>> GetPaidItemsAsync(Guid buyerId, DateTime from, DateTime until);
}
