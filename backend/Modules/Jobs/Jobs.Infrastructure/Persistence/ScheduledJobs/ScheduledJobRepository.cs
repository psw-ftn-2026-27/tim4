using Jobs.Application.ScheduledJobs;
using Jobs.Domain.ScheduledJobs;
using Microsoft.EntityFrameworkCore;

namespace Jobs.Infrastructure.Persistence.ScheduledJobs;

internal sealed class ScheduledJobRepository : IScheduledJobRepository
{
    private readonly JobsDbContext _dbContext;

    public ScheduledJobRepository(JobsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ScheduledJob?> GetAsync(Guid id)
    {
        return _dbContext.ScheduledJobs.FirstOrDefaultAsync(job => job.Id == id);
    }

    public Task<ScheduledJob?> GetByKindAndKeyAsync(string kind, string key)
    {
        return _dbContext.ScheduledJobs
            .Where(job => job.Kind == kind && job.Key == key)
            .OrderByDescending(job => job.Status == ScheduledJobStatus.Scheduled)
            .ThenByDescending(job => job.RunAt)
            .FirstOrDefaultAsync();
    }

    public Task<List<ScheduledJob>> GetRunningAsync()
    {
        return _dbContext.ScheduledJobs.Where(job => job.Status == ScheduledJobStatus.Running).ToListAsync();
    }

    public void Add(ScheduledJob job)
    {
        _dbContext.ScheduledJobs.Add(job);
    }
}
