using Games.Application.TreasureHuntAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Authorize(Roles = "administrator")]
[Route("api/games/treasure-hunts")]
public sealed class TreasureHuntAuthoringController : ControllerBase
{
    private readonly TreasureHuntAuthoringService _service;
    private readonly TreasureHuntAuthoringQueries _queries;

    public TreasureHuntAuthoringController(
        TreasureHuntAuthoringService service, TreasureHuntAuthoringQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<List<TreasureHuntDto>>> GetAll()
    {
        return await _queries.GetAllAsync();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TreasureHuntDetailsDto>> GetDetails(Guid id)
    {
        return await _queries.GetDetailsAsync(id);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromForm] TreasureHuntForm form)
    {
        var id = await _service.CreateAsync(await ToContentAsync(form));
        return CreatedAtAction(nameof(GetDetails), new { id }, id);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Edit(Guid id, [FromForm] TreasureHuntForm form)
    {
        await _service.EditAsync(id, await ToContentAsync(form));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }

    private static async Task<TreasureHuntContentDto> ToContentAsync(TreasureHuntForm form)
    {
        var locationChallenges = new List<HuntLocationChallengeContentDto>();
        foreach (var challenge in form.LocationChallenges ?? [])
        {
            var hiddenLocations = new List<HuntHiddenLocationContentDto>();
            foreach (var point in challenge.HiddenLocations ?? [])
            {
                hiddenLocations.Add(new HuntHiddenLocationContentDto(
                    point.Latitude, point.Longitude, await ReadImageAsync(point.Image), point.PointId));
            }

            locationChallenges.Add(new HuntLocationChallengeContentDto(
                challenge.StartLatitude, challenge.StartLongitude, hiddenLocations));
        }

        return new TreasureHuntContentDto(form.Name, form.Description, form.XpReward, form.Quiz, locationChallenges);
    }

    private static async Task<byte[]?> ReadImageAsync(IFormFile? image)
    {
        if (image is null)
        {
            return null;
        }

        using var buffer = new MemoryStream();
        await image.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    // The photos arrive as files in a multipart form, and Application must not name IFormFile,
    // so the parts of the content that carry photos have their own form records here.
    public sealed record TreasureHuntForm(
        string Name, string Description, int XpReward, HuntQuizContentDto Quiz,
        List<HuntLocationChallengeForm>? LocationChallenges);

    public sealed record HuntLocationChallengeForm(
        double? StartLatitude, double? StartLongitude, List<HuntHiddenLocationForm>? HiddenLocations);

    public sealed record HuntHiddenLocationForm(double? Latitude, double? Longitude, IFormFile? Image, Guid? PointId);
}
