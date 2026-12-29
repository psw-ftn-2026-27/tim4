using CodeMap.Application.ChangeImpact;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace CodeMap.Api;

[ApiController]
[Route("api/code-map/methods")]
[Authorize(Roles = "administrator")]
public sealed class ChangeImpactController : ControllerBase
{
    private readonly ChangeImpactQueries _impactQueries;

    public ChangeImpactController(ChangeImpactQueries impactQueries)
    {
        _impactQueries = impactQueries;
    }

    [HttpGet]
    public ActionResult<PageResult<MethodDto>> Search(
        [FromQuery] string? text, [FromQuery] string? module, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        _impactQueries.SearchMethods(text, module, page, pageSize);

    // The method is named in the query string, because its ID holds dots, colons and brackets.
    [HttpGet("impact")]
    public ActionResult<MethodImpactDto> GetImpact([FromQuery] string method) =>
        _impactQueries.GetMethodImpact(method);
}
