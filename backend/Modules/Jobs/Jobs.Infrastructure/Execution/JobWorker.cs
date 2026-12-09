using Jobs.Application.JobExecution;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jobs.Infrastructure.Execution;

// Runs due jobs every few seconds. Switched off with Jobs:WorkerEnabled = false (integration
// tests do this), so tests run jobs themselves and stay deterministic.
internal sealed class JobWorker : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(5);

    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<JobWorker> _logger;

    public JobWorker(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<JobWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!bool.Parse(_configuration["Jobs:WorkerEnabled"] ?? "true"))
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            // A failed tick must not stop the worker; the jobs it did not reach are due on the next tick.
            try
            {
                await TickAsync();
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "A tick of the job worker failed.");
            }
            await Task.Delay(TickInterval);
        }
    }

    private async Task TickAsync()
    {
        using (var scope = _serviceProvider.CreateScope())
        {
            var execution = scope.ServiceProvider.GetRequiredService<JobExecutionService>();
            await execution.RunDueRecurringJobsAsync(DateTime.UtcNow);
        }

        List<Guid> dueJobIds;
        using (var scope = _serviceProvider.CreateScope())
        {
            var queries = scope.ServiceProvider.GetRequiredService<JobExecutionQueries>();
            dueJobIds = await queries.GetDueJobIdsAsync(DateTime.UtcNow);
        }

        foreach (var jobId in dueJobIds)
        {
            // A job whose code failed (already recorded as an attempt) or that another worker claimed
            // first ends here and is logged; the other due jobs still run.
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var execution = scope.ServiceProvider.GetRequiredService<JobExecutionService>();
                await execution.RunJobAsync(jobId, DateTime.UtcNow);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Job {JobId} failed or could not be run.", jobId);
            }
        }
    }
}
