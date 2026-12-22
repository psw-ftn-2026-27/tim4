using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Jobs.Application.JobPreview;
using Jobs.Domain.ScheduledJobs;
using Jobs.Infrastructure.Persistence;
using Jobs.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Jobs.Tests.Integration.JobPreview;

public sealed class JobPreviewCommandTests : BaseIntegrationTest
{
    private static readonly DateTime RunAt = new(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc);

    public JobPreviewCommandTests(JobsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_schedules_a_probe_job()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<JobsDbContext>();
        var probeCountBefore = arrangeContext.ScheduledJobs.Count(job => job.Kind == ProbeJobHandler.ProbeKind);

        var response = await client.PostAsJsonAsync("/api/jobs/preview", new ScheduleProbeJobDto(RunAt, false));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Count(job => job.Kind == ProbeJobHandler.ProbeKind).Should().Be(probeCountBefore + 1);
        assertContext.ScheduledJobs.Should().Contain(job =>
            job.Kind == ProbeJobHandler.ProbeKind && job.RunAt == RunAt && job.Status == ScheduledJobStatus.Scheduled);
    }

    [Fact]
    public async Task Administrator_moves_a_scheduled_probe_job_to_a_new_moment()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var newRunAt = new DateTime(2027, 4, 2, 9, 30, 0, DateTimeKind.Utc);

        var response = await client.PutAsJsonAsync(
            $"/api/jobs/preview/{ScheduledJobSeed.FutureProbe.Key}", new RescheduleProbeJobDto(newRunAt));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        var stored = assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.FutureProbe.Id);
        stored.RunAt.Should().Be(newRunAt);
        stored.Status.Should().Be(ScheduledJobStatus.Scheduled);
    }

    [Fact]
    public async Task Probe_job_that_does_not_exist_cannot_be_moved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync("/api/jobs/preview/unknown-key", new RescheduleProbeJobDto(RunAt));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Should().NotContain(job => job.Key == "unknown-key");
    }

    [Fact]
    public async Task Administrator_cancels_a_scheduled_probe_job()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/jobs/preview/{ScheduledJobSeed.FutureProbe.Key}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.FutureProbe.Id)
            .Status.Should().Be(ScheduledJobStatus.Cancelled);
    }

    [Fact]
    public async Task Probe_job_that_is_no_longer_scheduled_cannot_be_moved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(
            $"/api/jobs/preview/{ScheduledJobSeed.CancelledProbe.Key}", new RescheduleProbeJobDto(RunAt));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Single(job => job.Id == ScheduledJobSeed.CancelledProbe.Id)
            .RunAt.Should().Be(ScheduledJobSeed.CancelledProbe.RunAt);
    }

    [Fact]
    public async Task Anonymous_user_cannot_schedule_a_probe_job()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/jobs/preview", new ScheduleProbeJobDto(RunAt, false));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_schedule_a_probe_job()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync("/api/jobs/preview", new ScheduleProbeJobDto(RunAt, false));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_move_a_probe_job()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(
            $"/api/jobs/preview/{ScheduledJobSeed.DueProbe.Key}", new RescheduleProbeJobDto(RunAt));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_move_a_probe_job()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync(
            $"/api/jobs/preview/{ScheduledJobSeed.DueProbe.Key}", new RescheduleProbeJobDto(RunAt));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_cancel_a_probe_job()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/jobs/preview/{ScheduledJobSeed.DueProbe.Key}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_cancel_a_probe_job()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/jobs/preview/{ScheduledJobSeed.DueProbe.Key}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
