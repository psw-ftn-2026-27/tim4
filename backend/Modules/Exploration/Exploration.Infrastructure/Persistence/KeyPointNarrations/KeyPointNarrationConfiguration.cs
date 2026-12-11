using Exploration.Domain.KeyPointNarrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.KeyPointNarrations;

internal static class KeyPointNarrationConfiguration
{
    public static void ConfigureKeyPointNarrations(this ModelBuilder modelBuilder)
    {
        ConfigureKeyPointNarration(modelBuilder.Entity<KeyPointNarration>());
    }

    private static void ConfigureKeyPointNarration(EntityTypeBuilder<KeyPointNarration> builder)
    {
        // A key point has at most one story; the database also guards it against two first takes
        // that arrive at the same moment (the second save becomes a 409).
        builder.HasIndex(narration => narration.KeyPointId).IsUnique();
        builder.HasIndex(narration => narration.TourId);

        builder.Ignore(narration => narration.ActiveTake);
        builder.Ignore(narration => narration.IsReady);

        builder.OwnsMany(narration => narration.Takes, takes =>
        {
            takes.ToJson();
            takes.Property(take => take.Source).HasConversion<string>();
            takes.OwnsOne(take => take.Audio);
            takes.Navigation(take => take.Audio).IsRequired();
            takes.OwnsOne(take => take.Transcript);
            takes.Navigation(take => take.Transcript).IsRequired();
            takes.OwnsOne(take => take.Voice);
            // Takes stored before trimming existed have no trim in their JSON and play whole.
            takes.OwnsOne(take => take.Trim);
        });
    }
}
