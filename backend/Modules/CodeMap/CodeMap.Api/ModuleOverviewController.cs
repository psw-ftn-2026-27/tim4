using CodeMap.Application.ModuleOverview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CodeMap.Api;

[ApiController]
[Route("api/code-map/modules")]
[Authorize(Roles = "administrator")]
public sealed class ModuleOverviewController : ControllerBase
{
    private readonly ModuleOverviewQueries _overviewQueries;

    public ModuleOverviewController(ModuleOverviewQueries overviewQueries)
    {
        _overviewQueries = overviewQueries;
    }

    [HttpGet]
    public ActionResult<ModuleMapDto> GetModuleMap() => _overviewQueries.GetModuleMap();
}
