using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Jobs.Application.JobPreview;
using Jobs.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Jobs.Tests.Integration.JobPreview;

public sealed class JobPreviewCommandTests : BaseIntegrationTest
{
    private static readonly DateTime RunAt = new(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc);

    public JobPreviewCommandTests(JobsApiFactory factory) : base(factory) { }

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
