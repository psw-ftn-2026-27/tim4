using Jobs.Application.ScheduledJobs;

namespace Jobs.Application.JobPreview;

public sealed class JobPreviewQueries
{
    private readonly IScheduledJobReadRepository _jobReadRepository;

    public JobPreviewQueries(IScheduledJobReadRepository jobReadRepository)
    {
        _jobReadRepository = jobReadRepository;
    }

    // Unpaged: probe jobs exist only on the platform's preview page.
    public async Task<ProbeJobsDto> GetProbeJobsAsync()
    {
        var jobs = await _jobReadRepository.GetByKindAsync(ProbeJobHandler.ProbeKind);
        var lastRecurringRunAt = await _jobReadRepository.GetLastSuccessfulRunAsync(ProbeRecurringJobHandler.ProbeKind);
        return new ProbeJobsDto(jobs, lastRecurringRunAt);
    }
}
