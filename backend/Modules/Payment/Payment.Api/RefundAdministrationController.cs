using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.RefundAdministration;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/refunds/administration")]
[Authorize(Roles = "administrator")]
public sealed class RefundAdministrationController : ControllerBase
{
    private readonly RefundAdministrationService _service;
    private readonly RefundAdministrationQueries _queries;

    public RefundAdministrationController(RefundAdministrationService service, RefundAdministrationQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<AdminRefundSummaryDto>>> GetRefundRequests(int page = 1, int pageSize = 20) =>
        await _queries.GetRefundRequestsAsync(page, pageSize);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AdminRefundRequestDto>> GetRefundRequest(Guid id) => await _queries.GetRefundRequestAsync(id);

    [HttpPost("{id:guid}/approve")]
    public async Task<ActionResult> ApproveRefund(Guid id, RefundDecisionDto dto)
    {
        await _service.ApproveRefundAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult> RejectRefund(Guid id, RefundDecisionDto dto)
    {
        await _service.RejectRefundAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult> AskForRefundClarification(Guid id, RefundClarificationDto dto)
    {
        await _service.AskForRefundClarificationAsync(User.GetUserId(), id, dto);
        return NoContent();
    }
}
