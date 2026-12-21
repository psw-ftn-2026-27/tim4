using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Jobs.Domain.ScheduledJobs;
using Jobs.Infrastructure.Persistence;
using Mail.Application.MailPreview;
using Mail.Application.MailSending;
using Shared.Tests;
using Xunit;

namespace Mail.Tests.Integration.MailPreview;

public sealed class MailPreviewCommandTests : BaseIntegrationTest
{
    private static readonly DateTime GatheringAt = new(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc);

    public MailPreviewCommandTests(MailApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_asks_for_a_probe_mail_and_it_waits_as_a_mail_job()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var recipient = $"{Guid.NewGuid()}@example.com";
        using var arrangeContext = Factory.CreateContext<JobsDbContext>();
        var mailJobCountBefore = arrangeContext.ScheduledJobs.Count(job => job.Kind == SendMailHandler.SendKind);

        var response = await client.PostAsJsonAsync("/api/mail/preview", new SendProbeMailDto(recipient, "Vukovi", GatheringAt));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Count(job => job.Kind == SendMailHandler.SendKind).Should().Be(mailJobCountBefore + 1);
        assertContext.ScheduledJobs
            .Where(job => job.Kind == SendMailHandler.SendKind)
            .AsEnumerable()
            .Should().ContainSingle(job => RecipientOf(job) == recipient && job.Status == ScheduledJobStatus.Scheduled);
    }

    [Fact]
    public async Task Anonymous_user_cannot_ask_for_a_probe_mail()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/mail/preview", new SendProbeMailDto("ana@example.com", "Vukovi", GatheringAt));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_ask_for_a_probe_mail()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync("/api/mail/preview", new SendProbeMailDto("ana@example.com", "Vukovi", GatheringAt));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string RecipientOf(ScheduledJob job)
    {
        return JsonSerializer.Deserialize<MailPayload>(job.Payload, JsonSerializerOptions.Web)!.Recipient;
    }
}
