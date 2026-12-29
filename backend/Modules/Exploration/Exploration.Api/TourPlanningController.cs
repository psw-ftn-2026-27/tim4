using Exploration.Application.TourPlanning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class TourPlanningController : ControllerBase
{
    private readonly TourPlanningQueries _planningQueries;

    public TourPlanningController(TourPlanningQueries planningQueries)
    {
        _planningQueries = planningQueries;
    }

    [HttpGet("{id:guid}/plan")]
    public async Task<ActionResult<TourPlanDto>> GetPlan(Guid id, [FromQuery] TourPlanRequestDto request)
    {
        return await _planningQueries.GetPlanAsync(id, User.GetUserId(), request);
    }
}
