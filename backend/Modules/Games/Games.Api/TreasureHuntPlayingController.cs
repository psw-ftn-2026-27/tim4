using Games.Application.TreasureHuntPlaying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

// Shares the route prefix with the administrator's TreasureHuntAuthoringController, which owns
// GET "" and GET "{id}", so the explorer's reads use their own paths.
[ApiController]
[Authorize(Roles = "explorer")]
[Route("api/games/treasure-hunts")]
public sealed class TreasureHuntPlayingController : ControllerBase
{
    private readonly TreasureHuntPlayingService _service;
    private readonly TreasureHuntPlayingQueries _queries;

    public TreasureHuntPlayingController(TreasureHuntPlayingService service, TreasureHuntPlayingQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet("published")]
    public async Task<ActionResult<List<PublishedTreasureHuntDto>>> GetPublished()
    {
        return await _queries.GetPublishedAsync(User.GetUserId());
    }

    [HttpGet("{id:guid}/play")]
    public async Task<ActionResult<TreasureHuntPlayDto>> GetHunt(Guid id)
    {
        return await _queries.GetHuntAsync(id, User.GetUserId());
    }

    [HttpGet("{id:guid}/leaderboard")]
    public async Task<ActionResult<PageResult<LeaderboardEntryDto>>> GetLeaderboard(
        Guid id, int page = 1, int pageSize = 20)
    {
        return await _queries.GetLeaderboardAsync(id, page, pageSize);
    }

    [HttpPost("{id:guid}/cart")]
    public async Task<ActionResult> AddToCart(Guid id)
    {
        await _service.AddToCartAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/attempt")]
    public async Task<ActionResult> Start(Guid id, HuntPositionDto position)
    {
        await _service.StartAsync(id, User.GetUserId(), position);
        return NoContent();
    }

    [HttpPost("{id:guid}/attempt/abandon")]
    public async Task<ActionResult> Abandon(Guid id)
    {
        await _service.AbandonAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/attempt/questions/{questionId:guid}/answer")]
    public async Task<ActionResult> AnswerQuestion(Guid id, Guid questionId, HuntQuestionAnswerDto answer)
    {
        await _service.AnswerQuestionAsync(id, User.GetUserId(), questionId, answer);
        return NoContent();
    }

    [HttpPost("{id:guid}/attempt/points/{pointId:guid}/check")]
    public async Task<ActionResult> CheckLocation(Guid id, Guid pointId, HuntPositionDto position)
    {
        await _service.CheckLocationAsync(id, User.GetUserId(), pointId, position);
        return NoContent();
    }
}
