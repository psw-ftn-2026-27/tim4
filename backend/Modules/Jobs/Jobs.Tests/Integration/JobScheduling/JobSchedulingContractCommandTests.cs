using FluentAssertions;
using Jobs.Contracts;
using Jobs.Domain.ScheduledJobs;
using Jobs.Infrastructure.Persistence;
using Jobs.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Jobs.Tests.Integration.JobScheduling;

public sealed class JobSchedulingContractCommandTests : BaseIntegrationTest
{
    public JobSchedulingContractCommandTests(JobsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Another_module_schedules_a_job_through_the_scheduler()
    {
        using var scope = Factory.Services.CreateScope();
        var scheduler = scope.ServiceProvider.GetRequiredService<IJobScheduler>();
        var runAt = new DateTime(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc);
        using var arrangeContext = Factory.CreateContext<JobsDbContext>();
        var jobCountBefore = arrangeContext.ScheduledJobs.Count();

        await scheduler.ScheduleAsync("games.podsetnik-okupljanje", "team-1", "{}", runAt);

        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Count().Should().Be(jobCountBefore + 1);
        var stored = assertContext.ScheduledJobs.Single(job => job.Kind == "games.podsetnik-okupljanje" && job.Key == "team-1");
        stored.Status.Should().Be(ScheduledJobStatus.Scheduled);
        stored.RunAt.Should().Be(runAt);
        stored.Payload.Should().Be("{}");
        stored.Attempts.Should().BeEmpty();
    }

    [Fact]
    public async Task Job_with_the_kind_and_key_of_a_scheduled_job_cannot_be_scheduled_again()
    {
        using var scope = Factory.Services.CreateScope();
        var scheduler = scope.ServiceProvider.GetRequiredService<IJobScheduler>();
        var scheduled = ScheduledJobSeed.FutureProbe;
        using var arrangeContext = Factory.CreateContext<JobsDbContext>();
        var jobCountBefore = arrangeContext.ScheduledJobs.Count();

        var schedule = () => scheduler.ScheduleAsync(scheduled.Kind, scheduled.Key, "{}", scheduled.RunAt.AddDays(1));

        await schedule.Should().ThrowAsync<DbUpdateException>();
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Count().Should().Be(jobCountBefore);
    }
}
