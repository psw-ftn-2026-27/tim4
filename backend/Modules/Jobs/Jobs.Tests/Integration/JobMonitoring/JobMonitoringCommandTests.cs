using System.Net;
using FluentAssertions;
using Jobs.Domain.ScheduledJobs;
using Jobs.Infrastructure.Persistence;
using Jobs.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Jobs.Tests.Integration.JobMonitoring;

public sealed class JobMonitoringCommandTests : BaseIntegrationTest
{
    public JobMonitoringCommandTests(JobsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_retries_a_failed_job_and_the_job_is_scheduled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var retriedAfter = DateTime.UtcNow;

        var response = await client.PostAsync($"/api/jobs/{ScheduledJobSeed.FailedReminder.Id}/retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        var stored = assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.FailedReminder.Id);
        stored.Status.Should().Be(ScheduledJobStatus.Scheduled);
        stored.RunAt.Should().BeOnOrAfter(retriedAfter);
        stored.Attempts.Should().HaveCount(ScheduledJobSeed.FailedReminder.Attempts.Count);
    }

    [Fact]
    public async Task Job_that_is_not_failed_cannot_be_retried()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/jobs/{ScheduledJobSeed.FutureProbe.Id}/retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        var stored = assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.FutureProbe.Id);
        stored.Status.Should().Be(ScheduledJobSeed.FutureProbe.Status);
        stored.RunAt.Should().Be(ScheduledJobSeed.FutureProbe.RunAt);
    }

    [Fact]
    public async Task Job_that_does_not_exist_cannot_be_retried()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();

        var response = await client.PostAsync($"/api/jobs/{unknownId}/retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Should().NotContain(job => job.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_retry_a_job()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/jobs/{ScheduledJobSeed.FailedReminder.Id}/retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_retry_a_job()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/jobs/{ScheduledJobSeed.FailedReminder.Id}/retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
