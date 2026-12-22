using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Discounts;

namespace Payment.Infrastructure.Persistence.Discounts;

internal static class DiscountConfiguration
{
    public static void ConfigureDiscounts(this ModelBuilder builder)
    {
        ConfigureDiscount(builder.Entity<Discount>());
    }

    private static void ConfigureDiscount(EntityTypeBuilder<Discount> builder)
    {
        builder.Property(discount => discount.Id).ValueGeneratedNever();
        builder.Ignore(discount => discount.ProductIds);
        builder.Property<Guid[]>("_productIds").HasColumnName("ProductIds");
        builder.OwnsOne(discount => discount.Period, period =>
        {
            period.Property(value => value.FirstDay).HasColumnName("FirstDay");
            period.Property(value => value.LastDay).HasColumnName("LastDay");
        });
        builder.Navigation(discount => discount.Period).IsRequired();
        builder.HasIndex(discount => discount.OwnerId);
    }
}
