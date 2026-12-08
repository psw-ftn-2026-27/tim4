using Jobs.Application.ScheduledJobs;

namespace Jobs.Application.JobExecution;

public sealed class JobExecutionQueries
{
    private readonly IScheduledJobReadRepository _jobReadRepository;

    public JobExecutionQueries(IScheduledJobReadRepository jobReadRepository)
    {
        _jobReadRepository = jobReadRepository;
    }

    public Task<List<Guid>> GetDueJobIdsAsync(DateTime now)
    {
        return _jobReadRepository.GetDueIdsAsync(now);
    }
}
