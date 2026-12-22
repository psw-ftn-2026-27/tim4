namespace Mail.Application.MailSending;

// Hands a composed mail to the mail server. Declared here and implemented in Infrastructure,
// so the application layer does not depend on SMTP.
public interface IMailTransport
{
    Task SendAsync(string recipient, string subject, string body);
}
