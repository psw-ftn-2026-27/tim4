using Microsoft.EntityFrameworkCore;
using Notifications.Application;
using Notifications.Domain.Notifications;
using Notifications.Domain.Preferences;
using Notifications.Infrastructure.Persistence.Notifications;
using Notifications.Infrastructure.Persistence.Preferences;

namespace Notifications.Infrastructure.Persistence;

internal sealed class NotificationsDbContext : DbContext, IUnitOfWork
{
    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options) { }

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreferences> NotificationPreferences => Set<NotificationPreferences>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("notifications");
        builder.ConfigureNotifications();
        builder.ConfigureNotificationPreferences();
    }
}
