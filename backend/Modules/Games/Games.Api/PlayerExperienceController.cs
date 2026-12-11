using Games.Application.PlayerExperience;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Authorize(Roles = "explorer")]
[Route("api/games/experience")]
public sealed class PlayerExperienceController : ControllerBase
{
    private readonly PlayerExperienceQueries _queries;

    public PlayerExperienceController(PlayerExperienceQueries queries)
    {
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<TotalXpDto>> GetTotalXp()
    {
        return await _queries.GetTotalXpAsync(User.GetUserId());
    }

    [HttpGet("history")]
    public async Task<ActionResult<PageResult<XpAwardDto>>> GetHistory(int page = 1, int pageSize = 20)
    {
        return await _queries.GetHistoryAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("titles")]
    public async Task<ActionResult<TitleProgressDto>> GetTitles()
    {
        return await _queries.GetTitlesAsync(User.GetUserId());
    }

    [HttpGet("badges")]
    public async Task<ActionResult<List<BadgeDto>>> GetBadges()
    {
        return await _queries.GetBadgesAsync(User.GetUserId());
    }
}
