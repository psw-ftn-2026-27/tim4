using Jobs.Domain.ScheduledJobs;

namespace Jobs.Application.ScheduledJobs;

public interface IScheduledJobRepository
{
    Task<ScheduledJob?> GetAsync(Guid id);
    // The scheduled job with this kind and key if there is one, otherwise the latest one, so a
    // job that already ran or was cancelled is still found and refuses the change itself.
    Task<ScheduledJob?> GetByKindAndKeyAsync(string kind, string key);
    Task<List<ScheduledJob>> GetRunningAsync();
    void Add(ScheduledJob job);
}
