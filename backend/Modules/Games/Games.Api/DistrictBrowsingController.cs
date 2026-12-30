using Games.Application.DistrictBrowsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/districts")]
[Authorize(Roles = "explorer")]
public sealed class DistrictBrowsingController : ControllerBase
{
    private readonly DistrictBrowsingQueries _queries;

    public DistrictBrowsingController(DistrictBrowsingQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public Task<DistrictMapDto> GetMap(DateOnly? day) => _queries.GetMapAsync(User.GetUserId(), day);

    [HttpGet("{id:guid}")]
    public Task<DistrictDetailsDto> GetDetails(Guid id, bool weekly = false, int page = 1, int pageSize = 10) =>
        _queries.GetDetailsAsync(id, User.GetUserId(), weekly, page, pageSize);
}
