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

        await execution.RecoverInterruptedJobsAsync(DateTime.UtcNow);

        using var assertContext = Factory.CreateContext<JobsDbContext>();
        var stored = assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.InterruptedProbe.Id);
        stored.Status.Should().Be(ScheduledJobStatus.Scheduled);
        stored.Attempts.Should().ContainSingle(attempt => attempt.Error != null);
    }

    [Fact]
    public async Task Due_job_whose_code_fails_is_scheduled_later_with_the_failure_recorded_and_reported()
    {
        using var scope = Factory.Services.CreateScope();
        var execution = scope.ServiceProvider.GetRequiredService<JobExecutionService>();
        var now = DateTime.UtcNow;

        var run = () => execution.RunJobAsync(ScheduledJobSeed.DueFailingProbe.Id, now);

        await run.Should().ThrowAsync<Exception>();
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        var stored = assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.DueFailingProbe.Id);
        stored.Status.Should().Be(ScheduledJobStatus.Scheduled);
        stored.RunAt.Should().BeAfter(now);
        stored.Attempts.Should().ContainSingle(attempt => attempt.Error != null);
    }

    [Fact]
    public async Task Due_periodic_job_becomes_one_scheduled_job_and_moves_to_its_next_occurrence()
    {
        using var scope = Factory.Services.CreateScope();
        var execution = scope.ServiceProvider.GetRequiredService<JobExecutionService>();
        var now = DateTime.UtcNow;

        await execution.RunDueRecurringJobsAsync(now);

        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Should().ContainSingle(job =>
            job.Kind == RecurringJobSeed.DueHourly.Kind && job.Status == ScheduledJobStatus.Scheduled);
        assertContext.RecurringJobs.Single(job => job.Id == RecurringJobSeed.DueHourly.Id)
            .NextRunAt.Should().BeAfter(now);
    }
}
