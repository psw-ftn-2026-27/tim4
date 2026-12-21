using Jobs.Application.JobMonitoring;
using Jobs.Application.JobPreview;
using Jobs.Application.ScheduledJobs;
using Jobs.Domain.ScheduledJobs;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Jobs.Infrastructure.Persistence.ScheduledJobs;

internal sealed class ScheduledJobReadRepository : IScheduledJobReadRepository
{
    private readonly JobsDbContext _dbContext;

    public ScheduledJobReadRepository(JobsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Guid>> GetDueIdsAsync(DateTime now)
    {
        return _dbContext.ScheduledJobs
            .Where(job => job.Status == ScheduledJobStatus.Scheduled && job.RunAt <= now)
            .OrderBy(job => job.RunAt)
            .Select(job => job.Id)
            .ToListAsync();
    }

    public Task<List<ProbeJobDto>> GetByKindAsync(string kind)
    {
        return _dbContext.ScheduledJobs
            .Where(job => job.Kind == kind)
            .OrderByDescending(job => job.RunAt)
            .Select(job => new ProbeJobDto(
                job.Key,
                job.Status,
                job.RunAt,
                job.Attempts.Count,
                job.Attempts.OrderByDescending(attempt => attempt.StartedAt).Select(attempt => attempt.Error).FirstOrDefault(),
                job.Status == ScheduledJobStatus.Succeeded
                    ? job.Attempts.Max(attempt => (DateTime?)attempt.StartedAt)
                    : null))
            .ToListAsync();
    }

    public Task<DateTime?> GetLastSuccessfulRunAsync(string kind)
    {
        return _dbContext.ScheduledJobs
            .Where(job => job.Kind == kind && job.Status == ScheduledJobStatus.Succeeded)
            .Select(job => job.Attempts.Max(attempt => (DateTime?)attempt.StartedAt))
            .MaxAsync();
    }

    public async Task<PageResult<MonitoredJobDto>> GetPageAsync(ScheduledJobStatus? status, int page, int pageSize)
    {
        var jobs = _dbContext.ScheduledJobs.AsQueryable();
        if (status is not null)
        {
            jobs = jobs.Where(job => job.Status == status);
        }
        var totalCount = await jobs.CountAsync();
        // The module is the part of Kind before the first dot, which JobKind guarantees exists.
        var items = await jobs.OrderByDescending(job => job.RunAt)
            .ThenBy(job => job.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(job => new MonitoredJobDto(
                job.Id,
                job.Kind.Substring(0, job.Kind.IndexOf(".")),
                job.Kind,
                job.RunAt,
                job.Status,
                job.Attempts.Count,
                job.Attempts.Select(attempt => new JobAttemptDto(attempt.StartedAt, attempt.Error)).ToList()))
            .ToListAsync();

        return new PageResult<MonitoredJobDto>(items, totalCount);
    }
}
