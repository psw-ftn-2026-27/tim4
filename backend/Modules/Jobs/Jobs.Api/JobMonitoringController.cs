using Jobs.Application.JobMonitoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Jobs.Api;

[ApiController]
[Route("api/jobs")]
[Authorize(Roles = "administrator")]
public sealed class JobMonitoringController : ControllerBase
{
    private readonly JobMonitoringService _monitoringService;
    private readonly JobMonitoringQueries _monitoringQueries;

    public JobMonitoringController(JobMonitoringService monitoringService, JobMonitoringQueries monitoringQueries)
    {
        _monitoringService = monitoringService;
        _monitoringQueries = monitoringQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<MonitoredJobDto>>> GetJobs(
        [FromQuery] JobSearchDto search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        await _monitoringQueries.GetJobsAsync(search, page, pageSize);

    [HttpPost("{id:guid}/retry")]
    public async Task<ActionResult> Retry(Guid id)
    {
        await _monitoringService.RetryJobAsync(id);
        return NoContent();
    }
}
