using Mail.Application.MailSending;

namespace Mail.Tests.Integration;

// A hand-written test double of the mail server: it records every mail it receives instead of sending it.
public sealed class RecordingMailTransport : IMailTransport
{
    private readonly List<SentMail> _sentMails = [];

    public IReadOnlyList<SentMail> SentMails => _sentMails;

    public Task SendAsync(string recipient, string subject, string body)
    {
        _sentMails.Add(new SentMail(recipient, subject, body));
        return Task.CompletedTask;
    }
}

public sealed record SentMail(string Recipient, string Subject, string Body);
