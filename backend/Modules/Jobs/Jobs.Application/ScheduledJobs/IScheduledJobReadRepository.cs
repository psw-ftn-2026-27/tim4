using Jobs.Application.JobPreview;

namespace Jobs.Application.ScheduledJobs;

public interface IScheduledJobReadRepository
{
    // Scheduled jobs whose moment has come or passed, the earliest first.
    Task<List<Guid>> GetDueIdsAsync(DateTime now);
    // Newest moment first.
    Task<List<ProbeJobDto>> GetByKindAsync(string kind);
    // When the latest successful run of a job of this kind started, or null if none succeeded.
    Task<DateTime?> GetLastSuccessfulRunAsync(string kind);
}
