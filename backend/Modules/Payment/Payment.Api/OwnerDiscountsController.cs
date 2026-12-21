using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.OwnerDiscounts;
using Payment.Application.Products;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/discounts")]
[Authorize(Roles = "explorer")]
public sealed class OwnerDiscountsController : ControllerBase
{
    private readonly OwnerDiscountsService _service;
    private readonly OwnerDiscountsQueries _queries;

    public OwnerDiscountsController(OwnerDiscountsService service, OwnerDiscountsQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<OwnerDiscountDto>>> GetMyDiscounts(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        await _queries.GetMyDiscountsAsync(User.GetUserId(), page, pageSize);

    [HttpGet("products")]
    public async Task<ActionResult<List<OwnerProductDto>>> GetMyDiscountableProducts() =>
        await _queries.GetMyDiscountableProductsAsync(User.GetUserId());

    [HttpGet("success")]
    public async Task<ActionResult<List<DiscountSuccessDto>>> GetDiscountsSuccess([FromQuery] List<Guid> ids) =>
        await _queries.GetDiscountsSuccessAsync(User.GetUserId(), ids);

    [HttpPost]
    public async Task<ActionResult> CreateDiscount(CreateDiscountDto dto)
    {
        await _service.CreateDiscountAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> ChangeDiscount(Guid id, ChangeDiscountDto dto)
    {
        await _service.ChangeDiscountAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteDiscount(Guid id)
    {
        await _service.DeleteDiscountAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("{id:guid}/end")]
    public async Task<ActionResult> EndDiscountEarly(Guid id)
    {
        await _service.EndDiscountEarlyAsync(User.GetUserId(), id);
        return NoContent();
    }
}
