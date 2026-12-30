using Games.Application.DuelPlaying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Authorize(Roles = "explorer")]
[Route("api/games/duels")]
public sealed class DuelPlayingController : ControllerBase
{
    private readonly DuelPlayingService _service;
    private readonly DuelPlayingQueries _queries;

    public DuelPlayingController(DuelPlayingService service, DuelPlayingQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DuelDto>> GetDuel(Guid id)
    {
        return await _queries.GetDuelAsync(id, User.GetUserId());
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Open(OpenDuelDto dto)
    {
        var id = await _service.OpenAsync(User.GetUserId(), dto);
        return StatusCode(201, id);
    }

    [HttpPost("join")]
    public async Task<ActionResult<Guid>> Join(JoinDuelDto dto)
    {
        return await _service.JoinByCodeAsync(User.GetUserId(), dto);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult> Cancel(Guid id)
    {
        await _service.CancelAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/answer")]
    public async Task<ActionResult> Answer(Guid id, AnswerDuelDto dto)
    {
        await _service.AnswerAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/surrender")]
    public async Task<ActionResult> Surrender(Guid id)
    {
        await _service.SurrenderAsync(id, User.GetUserId());
        return NoContent();
    }
}
