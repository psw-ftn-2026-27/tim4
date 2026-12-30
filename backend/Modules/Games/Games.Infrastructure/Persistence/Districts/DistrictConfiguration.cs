using Games.Domain.Districts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Districts;

internal static class DistrictConfiguration
{
    public static void ConfigureDistricts(this ModelBuilder builder)
    {
        ConfigureDistrict(builder.Entity<District>());
    }

    private static void ConfigureDistrict(EntityTypeBuilder<District> district)
    {
        district.Property(item => item.Id).ValueGeneratedNever();
        district.Property(item => item.Version).IsConcurrencyToken();
        district.OwnsMany(item => item.Boundary, ConfigureBoundaryPoint);
        district.Navigation(item => item.Boundary).HasField("_boundary");
        district.OwnsMany(item => item.Challenges, ConfigureChallenge);
        district.Navigation(item => item.Challenges).HasField("_challenges");
        district.OwnsMany(item => item.Completions, ConfigureCompletion);
        district.Navigation(item => item.Completions).HasField("_completions");
        district.OwnsMany(item => item.OwnershipChanges, ConfigureOwnershipChange);
        district.Navigation(item => item.OwnershipChanges).HasField("_ownershipChanges");
    }

    private static void ConfigureBoundaryPoint(OwnedNavigationBuilder<District, DistrictBoundaryPoint> point)
    {
        point.ToTable("DistrictBoundaryPoints");
        point.WithOwner().HasForeignKey("DistrictId");
        point.HasKey("DistrictId", nameof(DistrictBoundaryPoint.Order));
        point.Property(item => item.Order).ValueGeneratedNever();
    }

    private static void ConfigureChallenge(OwnedNavigationBuilder<District, DistrictChallenge> challenge)
    {
        challenge.ToTable("DistrictChallenges");
        challenge.WithOwner().HasForeignKey("DistrictId");
        challenge.HasKey(item => item.ChallengeId);
        challenge.Property(item => item.ChallengeId).ValueGeneratedNever();
    }

    private static void ConfigureCompletion(OwnedNavigationBuilder<District, DistrictCompletion> completion)
    {
        completion.ToTable("DistrictCompletions");
        completion.WithOwner().HasForeignKey("DistrictId");
        completion.HasKey("DistrictId", nameof(DistrictCompletion.PlayerId), nameof(DistrictCompletion.ChallengeId));
    }

    private static void ConfigureOwnershipChange(OwnedNavigationBuilder<District, DistrictOwnershipChange> change)
    {
        change.ToTable("DistrictOwnershipChanges");
        change.WithOwner().HasForeignKey("DistrictId");
        change.HasKey("DistrictId", nameof(DistrictOwnershipChange.Order));
        change.Property(item => item.Order).ValueGeneratedNever();
    }
}
