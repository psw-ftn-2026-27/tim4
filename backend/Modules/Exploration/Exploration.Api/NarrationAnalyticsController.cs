using Exploration.Application.NarrationAnalytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class NarrationAnalyticsController : ControllerBase
{
    private readonly NarrationAnalyticsQueries _analyticsQueries;

    public NarrationAnalyticsController(NarrationAnalyticsQueries analyticsQueries)
    {
        _analyticsQueries = analyticsQueries;
    }

    [HttpGet("mine/{tourId:guid}/listening-analytics")]
    public async Task<ActionResult<TourListeningAnalyticsDto>> GetByTour(Guid tourId)
    {
        return await _analyticsQueries.GetByTourAsync(tourId, User.GetUserId());
    }
}
