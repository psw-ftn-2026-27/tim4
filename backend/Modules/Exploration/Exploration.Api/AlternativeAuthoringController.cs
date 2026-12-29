using Exploration.Application.AlternativeAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class AlternativeAuthoringController : ControllerBase
{
    private readonly AlternativeAuthoringService _alternativeService;
    private readonly AlternativeAuthoringQueries _alternativeQueries;

    public AlternativeAuthoringController(
        AlternativeAuthoringService alternativeService,
        AlternativeAuthoringQueries alternativeQueries)
    {
        _alternativeService = alternativeService;
        _alternativeQueries = alternativeQueries;
    }

    [HttpGet("mine/{tourId:guid}/key-points/{keyPointId:guid}/alternatives")]
    public async Task<ActionResult<List<AlternativeDto>>> GetByKeyPoint(Guid tourId, Guid keyPointId)
    {
        return await _alternativeQueries.GetByKeyPointAsync(tourId, keyPointId, User.GetUserId());
    }

    [HttpPost("{tourId:guid}/key-points/{keyPointId:guid}/alternatives")]
    public async Task<ActionResult> Add(Guid tourId, Guid keyPointId, SaveAlternativeDto dto)
    {
        await _alternativeService.AddAsync(tourId, keyPointId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/alternatives/{alternativeId:guid}")]
    public async Task<ActionResult> Change(Guid tourId, Guid keyPointId, Guid alternativeId, SaveAlternativeDto dto)
    {
        await _alternativeService.ChangeAsync(tourId, keyPointId, alternativeId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/alternatives/{alternativeId:guid}/position")]
    public async Task<ActionResult> Move(Guid tourId, Guid keyPointId, Guid alternativeId, MoveAlternativeDto dto)
    {
        await _alternativeService.MoveAsync(tourId, keyPointId, alternativeId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{tourId:guid}/key-points/{keyPointId:guid}/alternatives/{alternativeId:guid}")]
    public async Task<ActionResult> Remove(Guid tourId, Guid keyPointId, Guid alternativeId)
    {
        await _alternativeService.RemoveAsync(tourId, keyPointId, alternativeId, User.GetUserId());
        return NoContent();
    }
}
