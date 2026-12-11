using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.TreasureHunts;

internal static class TreasureHuntConfiguration
{
    public static void ConfigureTreasureHunts(this ModelBuilder builder)
    {
        ConfigureTreasureHunt(builder.Entity<TreasureHunt>());
    }

    private static void ConfigureTreasureHunt(EntityTypeBuilder<TreasureHunt> hunt)
    {
        hunt.Property(item => item.Id).ValueGeneratedNever();
        hunt.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);

        hunt.OwnsOne(item => item.Quiz, ConfigureQuiz);
        hunt.Navigation(item => item.Quiz).IsRequired();

        hunt.OwnsMany(item => item.LocationChallenges, ConfigureLocationChallenge);
        hunt.Navigation(item => item.LocationChallenges).HasField("_locationChallenges");
    }

    private static void ConfigureQuiz(OwnedNavigationBuilder<TreasureHunt, HuntQuiz> quiz)
    {
        quiz.ToJson();
        quiz.OwnsOne(item => item.Location, ConfigureLocation);
        quiz.Navigation(item => item.Location).IsRequired();
        quiz.OwnsMany(item => item.Questions, ConfigureQuestion);
    }

    private static void ConfigureLocation(OwnedNavigationBuilder<HuntQuiz, Location> location)
    {
        location.Property(item => item.Latitude);
        location.Property(item => item.Longitude);
    }

    private static void ConfigureQuestion(OwnedNavigationBuilder<HuntQuiz, HuntQuestion> question)
    {
        question.OwnsMany(item => item.Options);
    }

    private static void ConfigureLocationChallenge(
        OwnedNavigationBuilder<TreasureHunt, HuntLocationChallenge> challenge)
    {
        challenge.ToTable("HuntLocationChallenges");
        challenge.WithOwner().HasForeignKey("TreasureHuntId");
        challenge.HasKey(item => item.Id);
        challenge.Property(item => item.Id).ValueGeneratedNever();

        challenge.OwnsMany(item => item.HiddenLocations, ConfigureHiddenLocation);
        challenge.Navigation(item => item.HiddenLocations).HasField("_hiddenLocations");
    }

    private static void ConfigureHiddenLocation(OwnedNavigationBuilder<HuntLocationChallenge, HiddenLocation> point)
    {
        point.ToTable("HuntHiddenLocations");
        point.WithOwner().HasForeignKey("HuntLocationChallengeId");
        point.HasKey("HuntLocationChallengeId", nameof(HiddenLocation.PointId));
        point.Property(item => item.PointId).ValueGeneratedNever();
    }
}
