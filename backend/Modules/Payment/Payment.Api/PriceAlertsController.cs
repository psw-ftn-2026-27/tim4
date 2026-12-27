using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PriceAlerts;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/price-alerts")]
[Authorize(Roles = "explorer")]
public sealed class PriceAlertsController : ControllerBase
{
    private readonly PriceAlertsService _service;
    private readonly PriceAlertsQueries _queries;

    public PriceAlertsController(PriceAlertsService service, PriceAlertsQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<List<PriceAlertDto>>> GetMyAlerts() =>
        await _queries.GetMyAlertsAsync(User.GetUserId());

    [HttpGet("form")]
    public async Task<ActionResult<PriceAlertFormDto>> GetForm([FromQuery] Guid entityId) =>
        await _queries.GetFormAsync(User.GetUserId(), entityId);

    [HttpPost]
    public async Task<ActionResult> SetAlert(SetPriceAlertDto dto)
    {
        await _service.SetAlertAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> ChangeTargetPrice(Guid id, ChangeTargetPriceDto dto)
    {
        await _service.ChangeTargetPriceAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> RemoveAlert(Guid id)
    {
        await _service.RemoveAlertAsync(User.GetUserId(), id);
        return NoContent();
    }
}
