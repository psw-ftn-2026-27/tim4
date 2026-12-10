using Jobs.Domain.RecurringJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Jobs.Infrastructure.Persistence.RecurringJobs;

internal static class RecurringJobConfiguration
{
    public static void ConfigureRecurringJobs(this ModelBuilder modelBuilder)
    {
        ConfigureRecurringJob(modelBuilder.Entity<RecurringJob>());
    }

    private static void ConfigureRecurringJob(EntityTypeBuilder<RecurringJob> builder)
    {
        builder.Property(job => job.Id).ValueGeneratedNever();
        builder.Property(job => job.Kind).HasMaxLength(200);
        builder.HasIndex(job => job.Kind).IsUnique();
    }
}
