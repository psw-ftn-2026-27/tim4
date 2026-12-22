using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.RefundAnalytics;

namespace Payment.Api;

[ApiController]
[Route("api/payment/refunds/analytics")]
[Authorize(Roles = "administrator")]
public sealed class RefundAnalyticsController : ControllerBase
{
    private readonly RefundAnalyticsQueries _queries;

    public RefundAnalyticsController(RefundAnalyticsQueries queries) { _queries = queries; }

    [HttpGet("statistics")]
    public async Task<ActionResult<RefundStatisticsDto>> GetStatistics(DateOnly from, DateOnly to) =>
        await _queries.GetStatisticsAsync(from, to);

    [HttpGet("buyers/{buyerId:guid}/risk")]
    public async Task<ActionResult<RefundRiskDto>> GetRisk(Guid buyerId) => await _queries.GetRiskAsync(buyerId);
}
