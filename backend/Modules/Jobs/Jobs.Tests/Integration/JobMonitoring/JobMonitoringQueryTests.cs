using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Jobs.Application.JobMonitoring;
using Jobs.Domain.ScheduledJobs;
using Jobs.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Jobs.Tests.Integration.JobMonitoring;

public sealed class JobMonitoringQueryTests : BaseIntegrationTest
{
    public JobMonitoringQueryTests(JobsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Overview_narrowed_to_failed_jobs_returns_only_them_with_the_error_of_every_attempt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var expected = ScheduledJobSeed.All.Where(job => job.Status == ScheduledJobStatus.Failed).ToList();

        var result = await client.GetFromJsonAsync<PageResult<MonitoredJobDto>>(
            "/api/jobs?status=Failed&pageSize=100", JsonOptions);

        result!.Items.Select(job => job.Id).Should().BeEquivalentTo(expected.Select(job => job.Id));
        result.TotalCount.Should().Be(expected.Count);
        var failed = result.Items.Single(job => job.Id == ScheduledJobSeed.FailedReminder.Id);
        failed.Module.Should().Be("tests");
        failed.AttemptCount.Should().Be(ScheduledJobSeed.FailedReminder.Attempts.Count);
        failed.Attempts.Select(attempt => attempt.Error)
            .Should().Equal(ScheduledJobSeed.FailedReminder.Attempts.Select(attempt => attempt.Error));
    }

    [Fact]
    public async Task Explorer_cannot_see_the_jobs_of_every_module()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/jobs");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
