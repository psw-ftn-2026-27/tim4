using Exploration.Application.AvailabilityAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class AvailabilityAuthoringController : ControllerBase
{
    private readonly AvailabilityAuthoringService _availabilityService;
    private readonly AvailabilityAuthoringQueries _availabilityQueries;

    public AvailabilityAuthoringController(
        AvailabilityAuthoringService availabilityService,
        AvailabilityAuthoringQueries availabilityQueries)
    {
        _availabilityService = availabilityService;
        _availabilityQueries = availabilityQueries;
    }

    [HttpGet("mine/{tourId:guid}/availability")]
    public async Task<ActionResult<List<KeyPointAvailabilityDto>>> GetByTour(Guid tourId)
    {
        return await _availabilityQueries.GetByTourAsync(tourId, User.GetUserId());
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/availability")]
    public async Task<ActionResult> ChangeAvailability(Guid tourId, Guid keyPointId, AvailabilityDto dto)
    {
        await _availabilityService.ChangeAvailabilityAsync(tourId, keyPointId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{tourId:guid}/key-points/{keyPointId:guid}/alternatives/{alternativeId:guid}/availability")]
    public async Task<ActionResult> ChangeAlternativeAvailability(Guid tourId, Guid keyPointId, Guid alternativeId, AvailabilityDto dto)
    {
        await _availabilityService.ChangeAlternativeAvailabilityAsync(tourId, keyPointId, alternativeId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{tourId:guid}/places/{placeId:guid}/close-temporarily")]
    public async Task<ActionResult> CloseTemporarily(Guid tourId, Guid placeId)
    {
        await _availabilityService.CloseTemporarilyAsync(tourId, placeId, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{tourId:guid}/key-points/{keyPointId:guid}/mark-as-secondary")]
    public async Task<ActionResult> MarkAsSecondary(Guid tourId, Guid keyPointId)
    {
        await _availabilityService.MarkAsSecondaryAsync(tourId, keyPointId, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{tourId:guid}/key-points/{keyPointId:guid}/mark-as-essential")]
    public async Task<ActionResult> MarkAsEssential(Guid tourId, Guid keyPointId)
    {
        await _availabilityService.MarkAsEssentialAsync(tourId, keyPointId, User.GetUserId());
        return NoContent();
    }
}
