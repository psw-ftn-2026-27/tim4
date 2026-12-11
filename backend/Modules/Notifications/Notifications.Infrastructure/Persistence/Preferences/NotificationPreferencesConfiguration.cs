using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Preferences;

namespace Notifications.Infrastructure.Persistence.Preferences;

internal static class NotificationPreferencesConfiguration
{
    public static void ConfigureNotificationPreferences(this ModelBuilder builder)
    {
        ConfigurePreferences(builder.Entity<NotificationPreferences>());
    }

    private static void ConfigurePreferences(EntityTypeBuilder<NotificationPreferences> builder)
    {
        builder.Property(preferences => preferences.Id).ValueGeneratedNever();
        // One record per user.
        builder.HasIndex(preferences => preferences.UserId).IsUnique();
        builder.PrimitiveCollection(preferences => preferences.TurnedOffTypes)
            .ElementType().HasConversion<string>().HasMaxLength(20);
    }
}
