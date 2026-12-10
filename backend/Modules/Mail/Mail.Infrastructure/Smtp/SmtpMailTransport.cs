using System.Net.Mail;
using Mail.Application.MailSending;

namespace Mail.Infrastructure.Smtp;

// Sends a mail through the SMTP server from configuration (Mailpit in local development).
internal sealed class SmtpMailTransport : IMailTransport
{
    private readonly string _host;
    private readonly int _port;
    private readonly string _from;

    public SmtpMailTransport(string host, int port, string from)
    {
        _host = host;
        _port = port;
        _from = from;
    }

    public async Task SendAsync(string recipient, string subject, string body)
    {
        using var client = new SmtpClient(_host, _port);
        using var message = new MailMessage(_from, recipient, subject, body);
        await client.SendMailAsync(message);
    }
}
