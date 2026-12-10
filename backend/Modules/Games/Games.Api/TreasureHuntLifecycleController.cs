using Games.Application.TreasureHuntLifecycle;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Authorize(Roles = "administrator")]
[Route("api/games/treasure-hunts")]
public sealed class TreasureHuntLifecycleController : ControllerBase
{
    private readonly TreasureHuntLifecycleService _service;

    public TreasureHuntLifecycleController(TreasureHuntLifecycleService service)
    {
        _service = service;
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult> Publish(Guid id, PublishTreasureHuntDto dto)
    {
        await _service.PublishAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/retire")]
    public async Task<ActionResult> Retire(Guid id)
    {
        await _service.RetireAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<ActionResult> Archive(Guid id)
    {
        await _service.ArchiveAsync(id);
        return NoContent();
    }
}
