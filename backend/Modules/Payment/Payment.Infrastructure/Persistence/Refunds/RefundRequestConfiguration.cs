using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Refunds;

namespace Payment.Infrastructure.Persistence.Refunds;

internal static class RefundRequestConfiguration
{
    public static void ConfigureRefundRequests(this ModelBuilder builder)
    {
        ConfigureRequest(builder.Entity<RefundRequest>());
        ConfigureMessage(builder.Entity<RefundMessage>());
    }

    private static void ConfigureRequest(EntityTypeBuilder<RefundRequest> builder)
    {
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.Version).IsConcurrencyToken();
        builder.Ignore(request => request.ResponseDeadline);
        builder.HasIndex(request => request.BuyerId);
        // An approved refund also reserves the item permanently; rejected requests retain their history.
        builder.HasIndex(request => request.PurchaseItemId).IsUnique()
            .HasFilter($"\"Status\" <> {(int)RefundStatus.Rejected}");
        builder.HasMany(request => request.Messages).WithOne().HasForeignKey("RefundRequestId")
            .IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(request => request.Messages).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void ConfigureMessage(EntityTypeBuilder<RefundMessage> builder)
    {
        builder.ToTable("RefundMessages");
        builder.Property(message => message.Id).ValueGeneratedNever();
    }
}
