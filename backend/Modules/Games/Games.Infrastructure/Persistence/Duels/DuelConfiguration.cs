using Games.Domain.Duels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Duels;

internal static class DuelConfiguration
{
    public static void ConfigureDuels(this ModelBuilder builder)
    {
        ConfigureDuel(builder.Entity<Duel>());
        ConfigureRound(builder.Entity<DuelRound>());
    }

    // The quiz is referenced by its ID only. The code is not unique in the database: an expired duel keeps its
    // code, which may be given to a new duel, so uniqueness among open duels (P7) is a rule of DuelOpening.
    // The rounds are an inner entity in their own table, loaded with the duel by DuelRepository.
    private static void ConfigureDuel(EntityTypeBuilder<Duel> duel)
    {
        duel.Property(item => item.Id).ValueGeneratedNever();
        duel.Property(item => item.Code)
            .HasConversion(code => code.Value, value => new DuelCode(value))
            .HasMaxLength(DuelCode.Length);
        duel.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        duel.HasIndex(item => item.Code);

        duel.HasMany(item => item.Rounds).WithOne().HasForeignKey("DuelId").IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        duel.Navigation(item => item.Rounds).HasField("_rounds");
    }

    // The question copy is a JSON column of the round row. The answers have their own table, one row per answer
    // keyed by the round and the player: each answer is its own insert, so two players answering at the same
    // moment never overwrite each other, and a second answer of the same player in a round is refused by the key
    // even when two requests race (P2).
    private static void ConfigureRound(EntityTypeBuilder<DuelRound> round)
    {
        round.ToTable("DuelRounds");
        round.Property(item => item.Id).ValueGeneratedNever();

        round.OwnsOne(item => item.Question, ConfigureQuestion);
        round.Navigation(item => item.Question).IsRequired();

        round.OwnsMany(item => item.Answers, ConfigureAnswer);
        round.Navigation(item => item.Answers).HasField("_answers");
    }

    private static void ConfigureQuestion(OwnedNavigationBuilder<DuelRound, DuelQuestion> question)
    {
        question.ToJson();
        question.OwnsMany(item => item.Options);
    }

    private static void ConfigureAnswer(OwnedNavigationBuilder<DuelRound, DuelAnswer> answer)
    {
        answer.ToTable("DuelAnswers");
        answer.WithOwner().HasForeignKey("DuelRoundId");
        answer.HasKey("DuelRoundId", nameof(DuelAnswer.PlayerId));
        answer.Property(item => item.PlayerId).ValueGeneratedNever();
    }
}
