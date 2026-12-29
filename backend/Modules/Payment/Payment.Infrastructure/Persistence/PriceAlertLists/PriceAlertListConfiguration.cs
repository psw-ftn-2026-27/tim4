using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.PriceAlertLists;

namespace Payment.Infrastructure.Persistence.PriceAlertLists;

internal static class PriceAlertListConfiguration
{
    public static void ConfigurePriceAlertLists(this ModelBuilder builder)
    {
        ConfigureList(builder.Entity<PriceAlertList>());
        ConfigureAlert(builder.Entity<PriceAlert>());
    }

    private static void ConfigureList(EntityTypeBuilder<PriceAlertList> builder)
    {
        builder.Property(list => list.Id).ValueGeneratedNever();
        // Of two requests that change the same buyer's alerts at once, the second save becomes a 409,
        // so the one-alert-per-product rule and the limit of ten hold.
        builder.Property(list => list.Version).IsConcurrencyToken();
        builder.HasIndex(list => list.BuyerId).IsUnique();
        builder.HasMany(list => list.Alerts).WithOne().HasForeignKey("PriceAlertListId")
            .IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(list => list.Alerts).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(list => list.AlertsAwaitingNotification);
    }

    private static void ConfigureAlert(EntityTypeBuilder<PriceAlert> builder)
    {
        builder.ToTable("PriceAlerts");
        builder.Property(alert => alert.Id).ValueGeneratedNever();
        builder.Ignore(alert => alert.IsActive);
        builder.Ignore(alert => alert.AwaitsNotification);
        builder.HasIndex(alert => alert.ProductId);
    }
}
