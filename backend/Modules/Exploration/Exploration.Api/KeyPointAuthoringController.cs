using Exploration.Application.KeyPointAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class KeyPointAuthoringController : ControllerBase
{
    private readonly KeyPointAuthoringService _keyPointService;
    private readonly KeyPointAuthoringQueries _keyPointQueries;

    public KeyPointAuthoringController(
        KeyPointAuthoringService keyPointService,
        KeyPointAuthoringQueries keyPointQueries)
    {
        _keyPointService = keyPointService;
        _keyPointQueries = keyPointQueries;
    }

    [HttpPost("{tourId:guid}/key-points")]
    public async Task<ActionResult> Add(Guid tourId, [FromForm] KeyPointDetailsDto dto, IFormFile? image)
    {
        await _keyPointService.AddAsync(tourId, User.GetUserId(), dto, await ReadBytesAsync(image));
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}")]
    public async Task<ActionResult> Update(Guid tourId, Guid keyPointId, [FromForm] KeyPointDetailsDto dto, IFormFile? image)
    {
        await _keyPointService.UpdateAsync(tourId, keyPointId, User.GetUserId(), dto, await ReadBytesAsync(image));
        return NoContent();
    }

    [HttpDelete("{tourId:guid}/key-points/{keyPointId:guid}")]
    public async Task<ActionResult> Remove(Guid tourId, Guid keyPointId, [FromQuery] double tourLengthInKm)
    {
        await _keyPointService.RemoveAsync(tourId, keyPointId, User.GetUserId(), tourLengthInKm);
        return NoContent();
    }

    [HttpPost("{tourId:guid}/key-points/{keyPointId:guid}/details")]
    public async Task<ActionResult> AddDetail(Guid tourId, Guid keyPointId, SaveKeyPointDetailDto dto)
    {
        await _keyPointService.AddDetailAsync(tourId, keyPointId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/details/{detailId:guid}")]
    public async Task<ActionResult> ChangeDetail(Guid tourId, Guid keyPointId, Guid detailId, SaveKeyPointDetailDto dto)
    {
        await _keyPointService.ChangeDetailAsync(tourId, keyPointId, detailId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{tourId:guid}/key-points/{keyPointId:guid}/details/{detailId:guid}")]
    public async Task<ActionResult> RemoveDetail(Guid tourId, Guid keyPointId, Guid detailId)
    {
        await _keyPointService.RemoveDetailAsync(tourId, keyPointId, detailId, User.GetUserId());
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/challenge")]
    public async Task<ActionResult> AttachChallenge(Guid tourId, Guid keyPointId, AttachChallengeDto dto)
    {
        await _keyPointService.AttachChallengeAsync(tourId, keyPointId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{tourId:guid}/key-points/{keyPointId:guid}/challenge")]
    public async Task<ActionResult> DetachChallenge(Guid tourId, Guid keyPointId)
    {
        await _keyPointService.DetachChallengeAsync(tourId, keyPointId, User.GetUserId());
        return NoContent();
    }

    [HttpGet("mine/{tourId:guid}/key-points/{keyPointId:guid}/challenge-suggestions")]
    public async Task<ActionResult<List<ChallengeSuggestionDto>>> GetChallengeSuggestions(Guid tourId, Guid keyPointId)
    {
        return await _keyPointQueries.GetChallengeSuggestionsAsync(tourId, keyPointId, User.GetUserId());
    }

    [HttpGet("mine/{tourId:guid}/key-points")]
    public async Task<ActionResult<List<KeyPointDto>>> GetByTour(Guid tourId)
    {
        return await _keyPointQueries.GetByTourAsync(tourId, User.GetUserId());
    }

    [HttpGet("mine/{tourId:guid}/key-points/{keyPointId:guid}/details")]
    public async Task<ActionResult<KeyPointWithDetailsDto>> GetDetails(Guid tourId, Guid keyPointId)
    {
        return await _keyPointQueries.GetDetailsAsync(tourId, keyPointId, User.GetUserId());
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
