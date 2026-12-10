using System.Text.Json;
using Jobs.Contracts;
using Mail.Contracts;

namespace Mail.Application.MailSending;

// The contract other modules use to ask for a mail. The mail becomes a job of its own, scheduled
// for now, so the caller's action ends before sending and a failed mail never undoes it.
public sealed class MailSendingService : IMailSender
{
    private readonly IJobScheduler _jobScheduler;

    public MailSendingService(IJobScheduler jobScheduler)
    {
        _jobScheduler = jobScheduler;
    }

    public Task RequestMailAsync(string recipient, string subject, string body, IReadOnlyDictionary<string, string> data)
    {
        var payload = JsonSerializer.Serialize(
            new MailPayload(recipient, subject, body, new Dictionary<string, string>(data)), JsonSerializerOptions.Web);
        return _jobScheduler.ScheduleAsync(SendMailHandler.SendKind, Guid.NewGuid().ToString(), payload, DateTime.UtcNow);
    }
}
