using Games.Application.DistrictAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/districts")]
[Authorize(Roles = "administrator")]
public sealed class DistrictAuthoringController : ControllerBase
{
    private readonly DistrictAuthoringService _authoringService;
    private readonly DistrictAuthoringQueries _queries;

    public DistrictAuthoringController(DistrictAuthoringService authoringService, DistrictAuthoringQueries queries)
    {
        _authoringService = authoringService;
        _queries = queries;
    }

    [HttpGet("available-challenges")]
    public Task<List<DistrictChallengeOptionDto>> GetAvailableChallenges() => _queries.GetAvailableChallengesAsync();

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(DistrictContentDto content)
    {
        return await _authoringService.CreateAsync(content);
    }
}
