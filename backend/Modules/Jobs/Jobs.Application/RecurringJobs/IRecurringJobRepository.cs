using Jobs.Domain.RecurringJobs;

namespace Jobs.Application.RecurringJobs;

public interface IRecurringJobRepository
{
    Task<List<RecurringJob>> GetDueAsync(DateTime now);
}
