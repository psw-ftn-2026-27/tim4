using Exploration.Application.NarrationPlayback;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-executions")]
[Authorize(Roles = "explorer")]
public sealed class NarrationPlaybackController : ControllerBase
{
    private readonly NarrationPlaybackService _playbackService;
    private readonly NarrationPlaybackQueries _playbackQueries;

    public NarrationPlaybackController(
        NarrationPlaybackService playbackService,
        NarrationPlaybackQueries playbackQueries)
    {
        _playbackService = playbackService;
        _playbackQueries = playbackQueries;
    }

    [HttpPost("{id:guid}/narration-listenings")]
    public async Task<ActionResult> RecordListening(Guid id, RecordListeningDto dto)
    {
        await _playbackService.RecordListeningAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpGet("{id:guid}/narrations")]
    public async Task<ActionResult<List<ExecutionNarrationDto>>> GetNarrations(Guid id)
    {
        return await _playbackQueries.GetByExecutionAsync(User.GetUserId(), id);
    }
}
