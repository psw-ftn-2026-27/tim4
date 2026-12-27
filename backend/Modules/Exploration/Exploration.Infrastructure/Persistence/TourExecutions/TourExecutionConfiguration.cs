using Exploration.Domain.TourExecutions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal static class TourExecutionConfiguration
{
    public static void ConfigureTourExecutions(this ModelBuilder modelBuilder)
    {
        ConfigureTourExecution(modelBuilder.Entity<TourExecution>());
    }

    private static void ConfigureTourExecution(EntityTypeBuilder<TourExecution> builder)
    {
        builder.Property(execution => execution.Status).HasConversion<string>().HasMaxLength(20);
        // Of two requests that change the same session at once, the second save becomes a 409.
        builder.Property(execution => execution.Version).IsConcurrencyToken();
        // A tourist has at most one session in progress; the database also guards it against two
        // starts that arrive at the same moment (the second save becomes a 409).
        builder.HasIndex(execution => execution.TouristId)
            .IsUnique()
            .HasFilter("\"Status\" = 'InProgress'");

        builder.OwnsOne(execution => execution.StartLocation);
        builder.Navigation(execution => execution.StartLocation).IsRequired();

        builder.OwnsMany(execution => execution.ReachedKeyPoints, reachedKeyPoints =>
        {
            reachedKeyPoints.ToJson();
        });

        builder.OwnsMany(execution => execution.ListenedNarrations, listenedNarrations =>
        {
            listenedNarrations.ToJson();
        });

        // Sessions stored before details could be found have no value in this column; see TourExecution.
        builder.OwnsMany(execution => execution.FoundDetails, foundDetails =>
        {
            foundDetails.ToJson();
        });

        // Sessions stored before stories could be unlocked have no value in this column; see TourExecution.
        builder.OwnsMany(execution => execution.UnlockedKeyPoints, unlockedKeyPoints =>
        {
            unlockedKeyPoints.ToJson();
            unlockedKeyPoints.Property(unlocked => unlocked.UnlockedBy).HasConversion<string>();
        });

        // Sessions stored before the path was recorded have no value in this column; see TourExecution.
        builder.OwnsMany(execution => execution.WalkedPositions, walkedPositions =>
        {
            walkedPositions.ToJson();
            walkedPositions.OwnsOne(walked => walked.Location);
            walkedPositions.Navigation(walked => walked.Location).IsRequired();
        });

        // Sessions stored before a session could be resumed have no value in this column; see TourExecution.
        builder.OwnsMany(execution => execution.Pauses, pauses =>
        {
            pauses.ToJson();
        });
    }
}
