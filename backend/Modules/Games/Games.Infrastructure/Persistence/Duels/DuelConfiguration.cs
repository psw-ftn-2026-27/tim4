using Games.Domain.Duels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Duels;

internal static class DuelConfiguration
{
    public static void ConfigureDuels(this ModelBuilder builder)
    {
        ConfigureDuel(builder.Entity<Duel>());
    }

    // The quiz is referenced by its ID only. The code is not unique in the database: an expired duel keeps its
    // code, which may be given to a new duel, so uniqueness among open duels (P7) is a rule of DuelOpening.
    private static void ConfigureDuel(EntityTypeBuilder<Duel> duel)
    {
        duel.Property(item => item.Id).ValueGeneratedNever();
        duel.Property(item => item.Code)
            .HasConversion(code => code.Value, value => new DuelCode(value))
            .HasMaxLength(DuelCode.Length);
        duel.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        duel.HasIndex(item => item.Code);
    }
}
