using Jobs.Application.JobExecution;
using Jobs.Contracts;
using Jobs.Domain.RecurringJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Jobs.Infrastructure.Persistence;

internal sealed class JobsModuleInitializer : IHostedService
{
    private readonly IServiceProvider _serviceProvider;

    public JobsModuleInitializer(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<JobsDbContext>();
        await dbContext.Database.MigrateAsync();

        // Recurring jobs are defined in the modules' code, so each start brings the stored
        // schedule in line with the handlers registered now.
        var now = DateTime.UtcNow;
        var recurringHandlers = scope.ServiceProvider.GetServices<IJobHandler>().OfType<IRecurringJobHandler>().ToList();
        var registeredKinds = recurringHandlers.Select(handler => handler.Kind).ToList();
        // A periodic job whose handler is no longer registered (removed from the code, or the probe
        // outside Development) would otherwise fail a new occurrence on every run.
        var orphaned = await dbContext.RecurringJobs.Where(job => !registeredKinds.Contains(job.Kind)).ToListAsync();
        dbContext.RecurringJobs.RemoveRange(orphaned);
        foreach (var handler in recurringHandlers)
        {
            var recurringJob = await dbContext.RecurringJobs.FirstOrDefaultAsync(job => job.Kind == handler.Kind);
            if (recurringJob is null)
            {
                dbContext.RecurringJobs.Add(new RecurringJob(handler.Kind, handler.Interval, now));
            }
            else
            {
                recurringJob.ChangeInterval(handler.Interval);
            }
        }
        await dbContext.SaveChangesAsync();

        var execution = scope.ServiceProvider.GetRequiredService<JobExecutionService>();
        await execution.RecoverInterruptedJobsAsync(now);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
