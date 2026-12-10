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

    // An explorer has at most one attempt per hunt: one in progress (P10), and a completed one
    // cannot be started again (P11).
    private static void ConfigureAttempt(EntityTypeBuilder<TreasureHuntAttempt> attempt)
    {
        attempt.Property(item => item.Id).ValueGeneratedNever();
        attempt.Ignore(item => item.FoundPointIds);
        attempt.Property<Guid[]>("_foundPointIds").HasColumnName("FoundPointIds");
        attempt.OwnsMany(item => item.QuizAnswers, ConfigureAnswer);
        attempt.Navigation(item => item.QuizAnswers).HasField("_quizAnswers");
        attempt.HasIndex(item => new { item.HuntId, item.UserId }).IsUnique();
        attempt.HasOne<TreasureHunt>().WithMany().HasForeignKey(item => item.HuntId);
    }

    private static void ConfigureAnswer(OwnedNavigationBuilder<TreasureHuntAttempt, HuntAnswer> answer)
    {
        answer.ToJson();
    }
}
