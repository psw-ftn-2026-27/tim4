using Jobs.Domain.ScheduledJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Jobs.Infrastructure.Persistence.ScheduledJobs;

internal static class ScheduledJobConfiguration
{
    public static void ConfigureScheduledJobs(this ModelBuilder modelBuilder)
    {
        ConfigureScheduledJob(modelBuilder.Entity<ScheduledJob>());
    }

    private static void ConfigureScheduledJob(EntityTypeBuilder<ScheduledJob> builder)
    {
        builder.Property(job => job.Id).ValueGeneratedNever();
        builder.Property(job => job.Kind).HasMaxLength(200);
        builder.Property(job => job.Key).HasMaxLength(200);
        builder.Property(job => job.Status).HasConversion<string>().HasMaxLength(20);
        // PostgreSQL's xmin changes on every update, so of two workers that start the same job
        // at once, the second save fails with a concurrency conflict.
        builder.Property<uint>("Version").IsRowVersion();
        // At most one scheduled job per kind and key; a second one is refused on save (409).
        builder.HasIndex(job => new { job.Kind, job.Key })
            .IsUnique()
            .HasFilter("\"Status\" = 'Scheduled'");

        builder.OwnsMany(job => job.Attempts, attempts =>
        {
            attempts.ToJson();
        });
    }
}
