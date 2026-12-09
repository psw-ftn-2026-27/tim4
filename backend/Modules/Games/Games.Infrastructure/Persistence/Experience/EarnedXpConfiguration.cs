using Games.Domain.Experience;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Experience;

internal static class EarnedXpConfiguration
{
    public static void ConfigureEarnedXps(this ModelBuilder builder)
    {
        ConfigureEarnedXp(builder.Entity<EarnedXp>());
    }

    private static void ConfigureEarnedXp(EntityTypeBuilder<EarnedXp> award)
    {
        award.Property(item => item.Id).ValueGeneratedNever();
        award.Property(item => item.Source).HasColumnName("ChallengeType");
        award.Property(item => item.SourceId).HasColumnName("ChallengeId");
        award.HasIndex(item => new { item.UserId, item.Source, item.SourceId })
            .HasDatabaseName("IX_XpAwards_UserId_ChallengeType_ChallengeId").IsUnique();
        award.HasIndex(item => new { item.UserId, item.EarnedAt, item.Id });
    }
}
