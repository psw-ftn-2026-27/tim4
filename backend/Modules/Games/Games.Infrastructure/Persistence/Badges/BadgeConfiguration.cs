using Games.Domain.Badges;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Badges;

internal static class BadgeConfiguration
{
    public static void ConfigureBadges(this ModelBuilder builder)
    {
        ConfigureBadge(builder.Entity<Badge>());
    }

    // No foreign key to the hunt: an archived hunt may be deleted, and its badges stay (they carry a copy of its name).
    // The place is stored as its number; the unique index on hunt and place backs up P4 in the database.
    private static void ConfigureBadge(EntityTypeBuilder<Badge> badge)
    {
        badge.Property(item => item.Id).ValueGeneratedNever();
        badge.Property(item => item.Place).HasConversion(place => place.Value, value => new BadgePlace(value));
        badge.HasIndex(item => new { item.HuntId, item.Place }).IsUnique();
        badge.HasIndex(item => item.UserId);
    }
}
