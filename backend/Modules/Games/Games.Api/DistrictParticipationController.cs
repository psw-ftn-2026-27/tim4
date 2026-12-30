using Games.Application.DistrictParticipation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/districts/me/nickname")]
[Authorize(Roles = "explorer")]
public sealed class DistrictParticipationController : ControllerBase
{
    private readonly DistrictParticipationService _participation;

    public DistrictParticipationController(DistrictParticipationService participation)
    {
        _participation = participation;
    }

    [HttpPut]
    public async Task<ActionResult> SetNickname(SetDistrictNicknameDto content)
    {
        await _participation.SetNicknameAsync(User.GetUserId(), content);
        return NoContent();
    }
}
