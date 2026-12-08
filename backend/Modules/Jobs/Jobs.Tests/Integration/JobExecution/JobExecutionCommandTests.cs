using FluentAssertions;
using Jobs.Application.JobExecution;
using Jobs.Domain.ScheduledJobs;
using Jobs.Infrastructure.Persistence;
using Jobs.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Jobs.Tests.Integration.JobExecution;

public sealed class JobExecutionCommandTests : BaseIntegrationTest
{
    public JobExecutionCommandTests(JobsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Due_job_runs_the_code_of_its_kind_and_is_recorded_as_succeeded()
    {
        using var scope = Factory.Services.CreateScope();
        var execution = scope.ServiceProvider.GetRequiredService<JobExecutionService>();

        await execution.RunJobAsync(ScheduledJobSeed.DueProbe.Id, DateTime.UtcNow);

        using var assertContext = Factory.CreateContext<JobsDbContext>();
        var stored = assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.DueProbe.Id);
        stored.Status.Should().Be(ScheduledJobStatus.Succeeded);
        stored.Attempts.Should().ContainSingle(attempt => attempt.Error == null);
    }

    [Fact]
    public async Task Job_cut_off_by_a_server_shutdown_is_scheduled_again_with_the_cut_off_run_recorded_as_failed()
    {
        using var scope = Factory.Services.CreateScope();
        var execution = scope.ServiceProvider.GetRequiredService<JobExecutionService>();

        await execution.RecoverInterruptedJobsAsync();

        using var assertContext = Factory.CreateContext<JobsDbContext>();
        var stored = assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.InterruptedProbe.Id);
        stored.Status.Should().Be(ScheduledJobStatus.Scheduled);
        stored.Attempts.Should().ContainSingle(attempt => attempt.Error != null);
    }
}
