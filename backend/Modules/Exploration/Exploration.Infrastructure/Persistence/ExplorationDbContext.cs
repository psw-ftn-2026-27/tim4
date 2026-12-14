using Exploration.Application;
using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence.KeyPointNarrations;
using Exploration.Infrastructure.Persistence.LocationSearchRecords;
using Exploration.Infrastructure.Persistence.TourExecutions;
using Exploration.Infrastructure.Persistence.TourPreferences;
using Exploration.Infrastructure.Persistence.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence;

internal sealed class ExplorationDbContext : DbContext, IUnitOfWork
{
    public ExplorationDbContext(DbContextOptions<ExplorationDbContext> options) : base(options) { }

    public DbSet<Tour> Tours => Set<Tour>();
    public DbSet<TourPreference> TourPreferences => Set<TourPreference>();
    public DbSet<LocationSearchRecord> LocationSearchRecords => Set<LocationSearchRecord>();
    public DbSet<TourExecution> TourExecutions => Set<TourExecution>();
    public DbSet<KeyPointNarration> KeyPointNarrations => Set<KeyPointNarration>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("exploration");
        builder.ConfigureTours();
        builder.ConfigureTourPreferences();
        builder.ConfigureLocationSearchRecords();
        builder.ConfigureTourExecutions();
        builder.ConfigureKeyPointNarrations();
    }
}
