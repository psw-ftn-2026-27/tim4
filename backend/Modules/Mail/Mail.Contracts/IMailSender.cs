namespace Mail.Contracts;

// How a module asks for a mail. The module owns the template: subject and body with places for
// data written as {name}, filled from data. The mail is sent in the background as a job of kind
// mail.send, so the call returns before the mail server is reached.
public interface IMailSender
{
    Task RequestMailAsync(string recipient, string subject, string body, IReadOnlyDictionary<string, string> data);
}
