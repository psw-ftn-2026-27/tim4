using Jobs.Application;
using Jobs.Application.JobExecution;
using Jobs.Application.JobMonitoring;
using Jobs.Application.JobPreview;
using Jobs.Application.JobScheduling;
using Jobs.Application.RecurringJobs;
using Jobs.Application.ScheduledJobs;
using Jobs.Contracts;
using Jobs.Infrastructure.Execution;
using Jobs.Infrastructure.Persistence;
using Jobs.Infrastructure.Persistence.RecurringJobs;
using Jobs.Infrastructure.Persistence.ScheduledJobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Jobs.Infrastructure;

public static class JobsModuleExtensions
{
    public static IServiceCollection AddJobsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<JobsDbContext>(configuration, "jobs");
        // The initializer is registered before the worker, so migrations run before the first tick.
        services.AddHostedService<JobsModuleInitializer>();
        services.AddHostedService<JobWorker>();
        services.AddAutoMapper(mapper => mapper.AddProfile<JobsMapperProfile>());

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<JobsDbContext>());
        services.AddScoped<IScheduledJobRepository, ScheduledJobRepository>();
        services.AddScoped<IScheduledJobReadRepository, ScheduledJobReadRepository>();
        services.AddScoped<IRecurringJobRepository, RecurringJobRepository>();

        services.AddScoped<IJobScheduler, JobSchedulingService>();
        services.AddScoped<JobExecutionService>();
        services.AddScoped<JobExecutionQueries>();
        services.AddScoped<JobPreviewService>();
        services.AddScoped<JobPreviewQueries>();
        services.AddScoped<JobMonitoringService>();
        services.AddScoped<JobMonitoringQueries>();

        // The probe jobs serve /design-preview/jobs only. Jobs:ProbeJobsEnabled is set in
        // appsettings.Development.json and by the integration tests, so the periodic probe does not
        // add a row every minute in any other environment.
        if (bool.Parse(configuration["Jobs:ProbeJobsEnabled"] ?? "false"))
        {
            services.AddScoped<IJobHandler, ProbeJobHandler>();
            services.AddScoped<IJobHandler, ProbeRecurringJobHandler>();
        }

        return services;
    }
}
