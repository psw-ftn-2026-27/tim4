using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Notifications;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal static class NotificationConfiguration
{
    public static void ConfigureNotifications(this ModelBuilder builder)
    {
        ConfigureNotification(builder.Entity<Notification>());
    }

    private static void ConfigureNotification(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(notification => notification.Id).ValueGeneratedNever();
        builder.Property(notification => notification.Type).HasConversion<string>().HasMaxLength(20);
        builder.OwnsOne(notification => notification.Link, link =>
            link.Property(value => value.Value).HasColumnName("Link"));
        // The bell and the list both read one recipient's notifications.
        builder.HasIndex(notification => notification.RecipientId);
    }
}
