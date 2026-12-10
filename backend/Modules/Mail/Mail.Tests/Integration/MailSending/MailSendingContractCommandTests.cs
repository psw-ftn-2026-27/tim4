using System.Text.Json;
using FluentAssertions;
using Jobs.Contracts;
using Jobs.Domain.ScheduledJobs;
using Jobs.Infrastructure.Persistence;
using Mail.Application.MailSending;
using Mail.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Mail.Tests.Integration.MailSending;

public sealed class MailSendingContractCommandTests : BaseIntegrationTest
{
    public MailSendingContractCommandTests(MailApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Mail_request_through_the_contract_schedules_a_mail_job_for_the_current_moment()
    {
        using var scope = Factory.Services.CreateScope();
        var mailSender = scope.ServiceProvider.GetRequiredService<IMailSender>();
        var recipient = $"{Guid.NewGuid()}@example.com";
        var data = new Dictionary<string, string> { ["nazivEkipe"] = "Vukovi" };
        using var arrangeContext = Factory.CreateContext<JobsDbContext>();
        var mailJobCountBefore = arrangeContext.ScheduledJobs.Count(job => job.Kind == SendMailHandler.SendKind);
        var before = DateTime.UtcNow;

        await mailSender.RequestMailAsync(recipient, "Okupljanje ekipe {nazivEkipe}", "Ekipa {nazivEkipe}.", data);

        using var assertContext = Factory.CreateContext<JobsDbContext>();
        assertContext.ScheduledJobs.Count(job => job.Kind == SendMailHandler.SendKind).Should().Be(mailJobCountBefore + 1);
        var stored = assertContext.ScheduledJobs
            .Where(job => job.Kind == SendMailHandler.SendKind)
            .AsEnumerable()
            .Single(job => RecipientOf(job) == recipient);
        stored.Status.Should().Be(ScheduledJobStatus.Scheduled);
        stored.RunAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
    }

    [Fact]
    public async Task Mail_job_hands_the_mail_server_a_mail_filled_with_the_data_of_the_request()
    {
        using var scope = Factory.Services.CreateScope();
        var mailJob = scope.ServiceProvider.GetServices<IJobHandler>().Single(handler => handler.Kind == SendMailHandler.SendKind);
        var recipient = $"{Guid.NewGuid()}@example.com";
        var payload = JsonSerializer.Serialize(
            new MailPayload(recipient, "Okupljanje ekipe {nazivEkipe}", "Ekipa {nazivEkipe} se okuplja {vremeOkupljanja}.",
                new Dictionary<string, string> { ["nazivEkipe"] = "Vukovi", ["vremeOkupljanja"] = "01.03.2027. u 18:00" }),
            JsonSerializerOptions.Web);

        await mailJob.RunAsync(Guid.NewGuid().ToString(), payload);

        Factory.MailTransport.SentMails.Should().ContainSingle(mail => mail.Recipient == recipient)
            .Which.Should().Be(new SentMail(recipient, "Okupljanje ekipe Vukovi", "Ekipa Vukovi se okuplja 01.03.2027. u 18:00."));
    }

    private static string RecipientOf(ScheduledJob job)
    {
        return JsonSerializer.Deserialize<MailPayload>(job.Payload, JsonSerializerOptions.Web)!.Recipient;
    }
}
