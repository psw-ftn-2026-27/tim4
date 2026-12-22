using Payment.Application.Refunds;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.CustomerRefunds;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/refunds")]
[Authorize(Roles = "explorer")]
public sealed class RefundController : ControllerBase
{
    private readonly RefundService _service;
    private readonly RefundQueries _queries;

    public RefundController(RefundService service, RefundQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet("form/{purchaseId:guid}/{purchaseItemId:guid}")]
    public async Task<ActionResult<RefundFormDto>> GetRefundForm(Guid purchaseId, Guid purchaseItemId) =>
        await _queries.GetRefundFormAsync(User.GetUserId(), purchaseId, purchaseItemId);

    [HttpPost]
    public async Task<ActionResult<Guid>> RequestRefund(RequestRefundDto dto) =>
        await _service.RequestRefundAsync(User.GetUserId(), dto);

    [HttpGet]
    public async Task<ActionResult<PageResult<RefundSummaryDto>>> GetMyRefundRequests(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        await _queries.GetMyRefundRequestsAsync(User.GetUserId(), page, pageSize);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RefundRequestDto>> GetRefundRequest(Guid id) =>
        await _queries.GetRefundRequestAsync(User.GetUserId(), id);

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult> SendRefundMessage(Guid id, SendRefundMessageDto dto)
    {
        await _service.SendRefundMessageAsync(User.GetUserId(), id, dto);
        return NoContent();
    }
}
