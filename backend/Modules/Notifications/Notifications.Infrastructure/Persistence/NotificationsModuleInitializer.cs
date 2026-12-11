using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Notifications.Domain.Notifications;

namespace Notifications.Infrastructure.Persistence;

internal sealed class NotificationsModuleInitializer : IHostedService
{
    private static readonly Guid FirstAdministrator = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid FirstExplorer = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid SecondExplorer = Guid.Parse("20000000-0000-0000-0000-000000000002");

    private readonly IServiceProvider _serviceProvider;
    private readonly bool _seedDemoData;

    public NotificationsModuleInitializer(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _seedDemoData = bool.TryParse(configuration["SeedDemoData"], out var seedDemoData) && seedDemoData;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        await dbContext.Database.MigrateAsync();

        if (_seedDemoData && !await dbContext.Notifications.AnyAsync())
        {
            dbContext.Notifications.AddRange(CreateDemoNotifications());
            await dbContext.SaveChangesAsync();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // Until a module sends notifications, these show the bell and the list on the demo accounts.
    private static List<Notification> CreateDemoNotifications()
    {
        var welcome = new Notification(FirstExplorer, NotificationType.Announcement, "Dobro došli na Explorer",
            "Ovde stižu obaveštenja iz svih delova platforme.", null);
        welcome.MarkAsRead();

        var club = new Notification(FirstExplorer, NotificationType.Club, "Poziv u klub",
            "Pozvani ste da se pridružite klubu ljubitelja tvrđava.", new NotificationLink("/social"));

        var payment = new Notification(FirstExplorer, NotificationType.Payment, "Uplata je primljena",
            "Uplata na vaš novčanik je evidentirana.", new NotificationLink("/payment"));

        var challenge = new Notification(SecondExplorer, NotificationType.Challenge, "Nov izazov u blizini",
            "U vašoj blizini je objavljen nov izazov.", new NotificationLink("/games"));

        var administrator = new Notification(FirstAdministrator, NotificationType.Announcement, "Obaveštenja su uključena",
            "Moduli od sada mogu da šalju notifikacije korisnicima.", null);

        return [welcome, club, payment, challenge, administrator];
    }
}
