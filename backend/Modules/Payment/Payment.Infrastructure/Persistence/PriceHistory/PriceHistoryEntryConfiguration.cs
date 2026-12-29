using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.PriceHistory;

namespace Payment.Infrastructure.Persistence.PriceHistory;

internal static class PriceHistoryEntryConfiguration
{
    public static void ConfigurePriceHistoryEntries(this ModelBuilder builder)
    {
        ConfigureEntry(builder.Entity<PriceHistoryEntry>());
    }

    private static void ConfigureEntry(EntityTypeBuilder<PriceHistoryEntry> builder)
    {
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.HasIndex(entry => new { entry.ProductId, entry.RecordedAt });
        builder.HasIndex(entry => new { entry.DiscountId, entry.Reason });
    }
}
