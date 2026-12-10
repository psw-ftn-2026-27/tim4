using Jobs.Application.ScheduledJobs;
using Shared.Domain;

namespace Jobs.Application.JobMonitoring;

public sealed class JobMonitoringQueries
{
    private readonly IScheduledJobReadRepository _jobReadRepository;

    public JobMonitoringQueries(IScheduledJobReadRepository jobReadRepository)
    {
        _jobReadRepository = jobReadRepository;
    }

    // Jobs of every module, newest moment first.
    public Task<PageResult<MonitoredJobDto>> GetJobsAsync(JobSearchDto search, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _jobReadRepository.GetPageAsync(search.Status, page, pageSize);
    }
}
