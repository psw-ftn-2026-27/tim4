using Games.Application.DuelRivalry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Authorize(Roles = "explorer")]
[Route("api/games/rivals")]
public sealed class DuelRivalryController : ControllerBase
{
    private readonly DuelRivalryQueries _queries;

    public DuelRivalryController(DuelRivalryQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<List<RivalDto>>> GetRivals()
    {
        return await _queries.GetRivalsAsync(User.GetUserId());
    }

    [HttpGet("{opponentId:guid}")]
    public async Task<ActionResult<RivalryDto>> GetRivalry(Guid opponentId)
    {
        return await _queries.GetRivalryAsync(User.GetUserId(), opponentId);
    }
}
