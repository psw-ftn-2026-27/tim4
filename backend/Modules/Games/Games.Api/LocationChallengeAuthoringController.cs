using Games.Application.LocationChallengeAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Games.Api;

[ApiController]
[Authorize(Roles = "administrator")]
[Route("api/games/location-challenges")]
public sealed class LocationChallengeAuthoringController : ControllerBase
{
    private readonly LocationChallengeAuthoringService _service;
    private readonly LocationChallengeAuthoringQueries _queries;

    public LocationChallengeAuthoringController(
        LocationChallengeAuthoringService service, LocationChallengeAuthoringQueries queries)
    {
        _service = service;
        _queries = queries;
    }
    [HttpGet("{id:guid}/admin")]
    public async Task<ActionResult<LocationChallengeDetailsDto>> GetDetails(Guid id)
    {
        return await _queries.GetDetailsAsync(id);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromForm] LocationChallengeForm form)
    {
        var points = new List<HiddenLocationContentDto>();
        foreach (var point in form.Points ?? [])
        {
            using var buffer = new MemoryStream();
            if (point.Image is not null)
            {
                await point.Image.CopyToAsync(buffer);
            }
            points.Add(new HiddenLocationContentDto(point.Latitude, point.Longitude, buffer.ToArray()));
        }

        var id = await _service.CreateAsync(new LocationChallengeContentDto(
            form.Name, form.StartLatitude, form.StartLongitude, form.XpReward, points));
        return CreatedAtAction(nameof(GetDetails), new { id }, id);
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult<object>> Publish(Guid id)
    {
        await _service.PublishAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/retire")]
    public async Task<ActionResult<object>> Retire(Guid id)
    {
        await _service.RetireAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/return-to-draft")]
    public async Task<ActionResult<object>> ReturnToDraft(Guid id)
    {
        await _service.ReturnToDraftAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/unarchive")]
    public async Task<ActionResult<object>> Unarchive(Guid id)
    {
        await _service.UnarchiveAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<ActionResult<object>> Archive(Guid id)
    {
        await _service.ArchiveAsync(id);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<object>> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }

    public sealed record LocationChallengeForm(
        string Name, [BindRequired] double StartLatitude, [BindRequired] double StartLongitude,
        int XpReward, List<HiddenLocationForm>? Points);

    public sealed record HiddenLocationForm(double? Latitude, double? Longitude, IFormFile? Image);
}
