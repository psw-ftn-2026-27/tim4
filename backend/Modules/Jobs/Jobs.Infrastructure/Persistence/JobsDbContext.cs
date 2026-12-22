using Jobs.Application;
using Jobs.Domain.RecurringJobs;
using Jobs.Domain.ScheduledJobs;
using Jobs.Infrastructure.Persistence.RecurringJobs;
using Jobs.Infrastructure.Persistence.ScheduledJobs;
using Microsoft.EntityFrameworkCore;

namespace Jobs.Infrastructure.Persistence;

internal sealed class JobsDbContext : DbContext, IUnitOfWork
{
    public JobsDbContext(DbContextOptions<JobsDbContext> options) : base(options) { }

    public DbSet<ScheduledJob> ScheduledJobs => Set<ScheduledJob>();
    public DbSet<RecurringJob> RecurringJobs => Set<RecurringJob>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("jobs");
        builder.ConfigureScheduledJobs();
        builder.ConfigureRecurringJobs();
    }
}
