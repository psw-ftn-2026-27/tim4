using System.Text.Json;
using Jobs.Contracts;
using Mail.Domain.MailTemplates;

namespace Mail.Application.MailSending;

// The code of a mail.send job. A missing piece of data (DomainException from Fill) or an
// unreachable mail server is an exception, which Jobs records as a failed attempt.
public sealed class SendMailHandler : IJobHandler
{
    public const string SendKind = "mail.send";

    private readonly IMailTransport _mailTransport;

    public SendMailHandler(IMailTransport mailTransport)
    {
        _mailTransport = mailTransport;
    }

    public string Kind => SendKind;

    public Task RunAsync(string key, string payload)
    {
        var mail = JsonSerializer.Deserialize<MailPayload>(payload, JsonSerializerOptions.Web)!;
        var (subject, body) = new MailTemplate(mail.Subject, mail.Body).Fill(mail.Data);
        return _mailTransport.SendAsync(mail.Recipient, subject, body);
    }
}
