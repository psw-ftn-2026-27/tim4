using Exploration.Application.NarrationAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class NarrationAuthoringController : ControllerBase
{
    private readonly NarrationAuthoringService _narrationService;
    private readonly NarrationAuthoringQueries _narrationQueries;

    public NarrationAuthoringController(
        NarrationAuthoringService narrationService,
        NarrationAuthoringQueries narrationQueries)
    {
        _narrationService = narrationService;
        _narrationQueries = narrationQueries;
    }

    [HttpPost("{tourId:guid}/key-points/{keyPointId:guid}/narration/takes")]
    public async Task<ActionResult> AddTake(Guid tourId, Guid keyPointId, [FromForm] AddNarrationTakeDto dto, IFormFile? audio)
    {
        await _narrationService.AddTakeAsync(tourId, keyPointId, User.GetUserId(), dto, await ReadBytesAsync(audio));
        return NoContent();
    }

    [HttpPost("{tourId:guid}/key-points/{keyPointId:guid}/narration/generated-takes")]
    public async Task<ActionResult> GenerateTake(Guid tourId, Guid keyPointId, GenerateNarrationTakeDto dto)
    {
        await _narrationService.GenerateTakeAsync(tourId, keyPointId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{tourId:guid}/key-points/{keyPointId:guid}/narration/takes/{takeId:guid}")]
    public async Task<ActionResult> RemoveTake(Guid tourId, Guid keyPointId, Guid takeId)
    {
        await _narrationService.RemoveTakeAsync(tourId, keyPointId, takeId, User.GetUserId());
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/narration/active-take/{takeId:guid}")]
    public async Task<ActionResult> ChooseActiveTake(Guid tourId, Guid keyPointId, Guid takeId)
    {
        await _narrationService.ChooseActiveTakeAsync(tourId, keyPointId, takeId, User.GetUserId());
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/narration/takes/{takeId:guid}/trim")]
    public async Task<ActionResult> TrimTake(Guid tourId, Guid keyPointId, Guid takeId, TrimNarrationTakeDto dto)
    {
        await _narrationService.TrimTakeAsync(tourId, keyPointId, takeId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{tourId:guid}/key-points/{keyPointId:guid}/narration/takes/{takeId:guid}/trim")]
    public async Task<ActionResult> RemoveTakeTrim(Guid tourId, Guid keyPointId, Guid takeId)
    {
        await _narrationService.RemoveTakeTrimAsync(tourId, keyPointId, takeId, User.GetUserId());
        return NoContent();
    }

    [HttpGet("mine/{tourId:guid}/narrations")]
    public async Task<ActionResult<List<KeyPointNarrationDto>>> GetByTour(Guid tourId)
    {
        return await _narrationQueries.GetByTourAsync(tourId, User.GetUserId());
    }

    private static async Task<byte[]?> ReadBytesAsync(IFormFile? file)
    {
        if (file is null)
        {
            return null;
        }

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        return stream.ToArray();
    }
}
