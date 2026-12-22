using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Jobs.Application.JobPreview;
using Jobs.Domain.ScheduledJobs;
using Jobs.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Jobs.Tests.Integration.JobPreview;

public sealed class JobPreviewQueryTests : BaseIntegrationTest
{
    public JobPreviewQueryTests(JobsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_every_probe_job_with_its_state_and_attempts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/jobs/preview");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ProbeJobsDto>(JsonOptions);
        var expectedKeys = ScheduledJobSeed.All
            .Where(job => job.Kind == ProbeJobHandler.ProbeKind)
            .Select(job => job.Key);
        body!.Jobs.Select(job => job.Key).Should().BeEquivalentTo(expectedKeys);
        var interrupted = body.Jobs.Single(job => job.Key == ScheduledJobSeed.InterruptedProbe.Key);
        interrupted.Status.Should().Be(ScheduledJobStatus.Running);
        interrupted.AttemptCount.Should().Be(ScheduledJobSeed.InterruptedProbe.Attempts.Count);
        body.Jobs.Single(job => job.Key == ScheduledJobSeed.CancelledProbe.Key)
            .Status.Should().Be(ScheduledJobStatus.Cancelled);
    }
}
