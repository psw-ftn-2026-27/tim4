namespace Mail.Application.MailSending;

// The payload of a mail.send job: everything needed to compose and send the mail.
public sealed record MailPayload(string Recipient, string Subject, string Body, Dictionary<string, string> Data);
