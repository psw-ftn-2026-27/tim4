using Jobs.Application.JobMonitoring;
using Jobs.Application.JobPreview;
using Jobs.Domain.ScheduledJobs;
using Shared.Domain;

namespace Jobs.Application.ScheduledJobs;

public interface IScheduledJobReadRepository
{
    // Scheduled jobs whose moment has come or passed, the earliest first.
    Task<List<Guid>> GetDueIdsAsync(DateTime now);
    // Newest moment first.
    Task<List<ProbeJobDto>> GetByKindAsync(string kind);
    // When the latest successful run of a job of this kind started, or null if none succeeded.
    Task<DateTime?> GetLastSuccessfulRunAsync(string kind);
    // One page of the jobs of every module in the given state, or in any state when it is null; newest moment first.
    Task<PageResult<MonitoredJobDto>> GetPageAsync(ScheduledJobStatus? status, int page, int pageSize);
}
