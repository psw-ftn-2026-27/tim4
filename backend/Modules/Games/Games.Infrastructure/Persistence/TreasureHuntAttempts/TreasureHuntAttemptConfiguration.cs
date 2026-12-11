using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.TreasureHuntAttempts;

internal static class TreasureHuntAttemptConfiguration
{
    public static void ConfigureTreasureHuntAttempts(this ModelBuilder builder)
    {
        ConfigureAttempt(builder.Entity<TreasureHuntAttempt>());
    }

    // An explorer may have several attempts per hunt, because a new one can start after an abandoned one.
    // At most one in progress and no new one after a completed one are rules of HuntStarting, not of the index.
    private static void ConfigureAttempt(EntityTypeBuilder<TreasureHuntAttempt> attempt)
    {
        attempt.Property(item => item.Id).ValueGeneratedNever();
        attempt.Ignore(item => item.FoundPointIds);
        attempt.Property<Guid[]>("_foundPointIds").HasColumnName("FoundPointIds");
        attempt.OwnsMany(item => item.QuizAnswers, ConfigureAnswer);
        attempt.Navigation(item => item.QuizAnswers).HasField("_quizAnswers");
        attempt.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        attempt.HasIndex(item => new { item.HuntId, item.UserId });
        attempt.HasOne<TreasureHunt>().WithMany().HasForeignKey(item => item.HuntId);
    }

    private static void ConfigureAnswer(OwnedNavigationBuilder<TreasureHuntAttempt, HuntAnswer> answer)
    {
        answer.ToJson();
    }
}
