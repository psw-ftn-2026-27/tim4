using Jobs.Contracts;
using Mail.Application.MailPreview;
using Mail.Application.MailSending;
using Mail.Contracts;
using Mail.Infrastructure.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Mail.Infrastructure;

public static class MailModuleExtensions
{
    // Mail stores nothing of its own, so it has no DbContext: a mail lives in its mail.send job.
    public static IServiceCollection AddMailModule(this IServiceCollection services, IConfiguration configuration)
    {
        // The settings are read when a mail is sent, so blank production values do not stop the startup.
        services.AddScoped<IMailTransport>(_ => new SmtpMailTransport(
            configuration["Mail:Host"]!,
            int.Parse(configuration["Mail:Port"]!),
            configuration["Mail:From"]!));

        services.AddScoped<IMailSender, MailSendingService>();
        services.AddScoped<IJobHandler, SendMailHandler>();
        services.AddScoped<MailPreviewService>();

        return services;
    }
}
