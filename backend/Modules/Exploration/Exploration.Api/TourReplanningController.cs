using Exploration.Application.TourReplanning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-executions/active")]
[Authorize(Roles = "explorer")]
public sealed class TourReplanningController : ControllerBase
{
    private readonly TourReplanningService _replanningService;

    public TourReplanningController(TourReplanningService replanningService)
    {
        _replanningService = replanningService;
    }

    [HttpPost("closed-places")]
    public async Task<ActionResult<ReplanningResultDto>> ReportClosed(ReportClosedDto dto)
    {
        return await _replanningService.ReportClosedAsync(User.GetUserId(), dto);
    }

    [HttpPost("accepted-plan-changes")]
    public async Task<ActionResult<ReplanningResultDto>> AcceptPlanChange(PlanChangeDto dto)
    {
        return await _replanningService.AcceptPlanChangeAsync(User.GetUserId(), dto);
    }

    [HttpPost("declined-plan-changes")]
    public async Task<ActionResult> KeepPlan(PlanChangeDto dto)
    {
        await _replanningService.KeepPlanAsync(User.GetUserId(), dto);
        return NoContent();
    }
}
