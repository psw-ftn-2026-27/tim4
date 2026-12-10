using Jobs.Application.RecurringJobs;
using Jobs.Domain.RecurringJobs;
using Microsoft.EntityFrameworkCore;

namespace Jobs.Infrastructure.Persistence.RecurringJobs;

internal sealed class RecurringJobRepository : IRecurringJobRepository
{
    private readonly JobsDbContext _dbContext;

    public RecurringJobRepository(JobsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<RecurringJob>> GetDueAsync(DateTime now)
    {
        return _dbContext.RecurringJobs.Where(job => job.NextRunAt <= now).ToListAsync();
    }
}
