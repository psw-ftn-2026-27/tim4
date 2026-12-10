using Games.Application.Goals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Authorize(Roles = "explorer")]
[Route("api/games/goals")]
public sealed class GoalsController : ControllerBase
{
    private readonly GoalsService _service;
    private readonly GoalsQueries _queries;

    public GoalsController(GoalsService service, GoalsQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<List<PersonalGoalDto>>> GetActive()
    {
        return await _queries.GetActiveAsync(User.GetUserId());
    }

    [HttpGet("history")]
    public async Task<ActionResult<PageResult<PersonalGoalDto>>> GetHistory(int page = 1, int pageSize = 20)
    {
        return await _queries.GetHistoryAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("statistics")]
    public async Task<ActionResult<List<GoalStatisticsDto>>> GetStatistics()
    {
        return await _queries.GetStatisticsAsync(User.GetUserId());
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateGoalDto dto)
    {
        var id = await _service.CreateAsync(User.GetUserId(), dto);
        return StatusCode(201, id);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, UpdateGoalDto dto)
    {
        await _service.UpdateAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(User.GetUserId(), id);
        return NoContent();
    }
}
