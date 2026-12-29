using Exploration.Application.SearchAnalytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/location-searches")]
[Authorize(Roles = "explorer")]
public sealed class SearchAnalyticsController : ControllerBase
{
    private readonly SearchAnalyticsQueries _analyticsQueries;

    public SearchAnalyticsController(SearchAnalyticsQueries analyticsQueries)
    {
        _analyticsQueries = analyticsQueries;
    }

    [HttpGet("analytics")]
    public async Task<ActionResult<SearchAreaAnalyticsDto>> GetArea([FromQuery] double south, [FromQuery] double west,
        [FromQuery] double north, [FromQuery] double east, [FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetAreaAsync(south, west, north, east, from, to);
    }

    [HttpGet("zones/{row:int}/{column:int}")]
    public async Task<ActionResult<SearchZoneDetailsDto>> GetZone(int row, int column, [FromQuery] DateOnly from,
        [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetZoneAsync(row, column, from, to);
    }
}
