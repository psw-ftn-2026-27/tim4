using Jobs.Application.JobPreview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jobs.Api;

[ApiController]
[Route("api/jobs/preview")]
[Authorize(Roles = "administrator")]
public sealed class JobPreviewController : ControllerBase
{
    private readonly JobPreviewService _previewService;
    private readonly JobPreviewQueries _previewQueries;

    public JobPreviewController(JobPreviewService previewService, JobPreviewQueries previewQueries)
    {
        _previewService = previewService;
        _previewQueries = previewQueries;
    }

    [HttpGet]
    public async Task<ActionResult<ProbeJobsDto>> GetProbeJobs()
    {
        return await _previewQueries.GetProbeJobsAsync();
    }

    [HttpPost]
    public async Task<ActionResult> Schedule(ScheduleProbeJobDto dto)
    {
        await _previewService.ScheduleProbeJobAsync(dto);
        return NoContent();
    }

    [HttpPut("{key}")]
    public async Task<ActionResult> Reschedule(string key, RescheduleProbeJobDto dto)
    {
        await _previewService.RescheduleProbeJobAsync(key, dto);
        return NoContent();
    }

    [HttpPost("{key}/cancel")]
    public async Task<ActionResult> Cancel(string key)
    {
        await _previewService.CancelProbeJobAsync(key);
        return NoContent();
    }
}
