using Exploration.Application;
using Exploration.Application.AlternativeAuthoring;
using Exploration.Application.AvailabilityAuthoring;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Application.KeyPointNarrations;
using Exploration.Application.NarrationAnalytics;
using Exploration.Application.LocationSearchRecords;
using Exploration.Application.LocationSearches;
using Exploration.Application.NarrationAudio;
using Exploration.Application.NarrationAuthoring;
using Exploration.Application.NarrationPlayback;
using Exploration.Application.SearchAnalytics;
using Exploration.Application.TourAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.TourExecutions;
using Exploration.Application.TourPlanning;
using Exploration.Application.TourPreferences;
using Exploration.Application.TourReplanning;
using Exploration.Application.Tours;
using Exploration.Contracts;
using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Audio;
using Exploration.Infrastructure.Persistence;
using Exploration.Infrastructure.Persistence.KeyPointNarrations;
using Exploration.Infrastructure.Persistence.LocationSearchRecords;
using Exploration.Infrastructure.Persistence.TourExecutions;
using Exploration.Infrastructure.Persistence.TourPreferences;
using Exploration.Infrastructure.Persistence.Tours;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Exploration.Infrastructure;

public static class ExplorationModuleExtensions
{
    public static IServiceCollection AddExplorationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<ExplorationDbContext>(configuration, "exploration");
        services.AddHostedService<ExplorationModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<ExplorationMapperProfile>());

        services.AddScoped<ITourRepository, TourRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ExplorationDbContext>());
        services.AddScoped<ITourReadRepository, TourReadRepository>();
        services.AddScoped<ITourPreferenceRepository, TourPreferenceRepository>();
        services.AddScoped<ITourPreferenceReadRepository, TourPreferenceReadRepository>();
        services.AddScoped<ILocationSearchRecordRepository, LocationSearchRecordRepository>();
        services.AddScoped<ITourExecutionRepository, TourExecutionRepository>();
        services.AddScoped<ITourExecutionReadRepository, TourExecutionReadRepository>();
        services.AddScoped<PathPlanning>();
        services.AddScoped<TourStarting>();
        services.AddScoped<TourResuming>();
        services.AddScoped<TourWalking>();
        services.AddScoped<IKeyPointNarrationRepository, KeyPointNarrationRepository>();
        services.AddScoped<IKeyPointNarrationReadRepository, KeyPointNarrationReadRepository>();
        services.AddScoped<NarrationEditing>();
        services.AddScoped<TourPublishing>();
        services.AddScoped<NarrationListening>();
        services.AddScoped<ListeningAnalytics>();
        // Outside the build output only when configured; tests point it at a temporary folder.
        var audioFolder = configuration["Exploration:AudioFolder"] ?? Path.Combine(AppContext.BaseDirectory, "audio");
        services.AddSingleton<IAudioStorage>(new DiskAudioStorage(audioFolder));
        services.AddScoped<DetailFinding>();
        services.AddScoped<StoryUnlocking>();
        services.AddScoped<DetailFindingOverview>();
        services.AddScoped<ExecutionHistory>();
        services.AddScoped<ChallengeAnalytics>();
        services.AddScoped<SearchZoneAnalytics>();

        services.AddScoped<TourAuthoringService>();
        services.AddScoped<TourAuthoringQueries>();
        services.AddScoped<TourBrowsingService>();
        services.AddScoped<TourBrowsingQueries>();
        services.AddScoped<TourPlanningQueries>();
        services.AddScoped<TourPreferencesService>();
        services.AddScoped<TourPreferencesQueries>();
        services.AddScoped<KeyPointAuthoringService>();
        services.AddScoped<KeyPointAuthoringQueries>();
        services.AddScoped<AvailabilityAuthoringService>();
        services.AddScoped<AvailabilityAuthoringQueries>();
        services.AddScoped<AlternativeAuthoringService>();
        services.AddScoped<AlternativeAuthoringQueries>();
        services.AddScoped<LocationSearchesService>();
        services.AddScoped<TourExecutionsService>();
        services.AddScoped<TourExecutionsQueries>();
        services.AddScoped<TourReplanningService>();
        services.AddScoped<NarrationAuthoringService>();
        services.AddScoped<NarrationAuthoringQueries>();
        services.AddScoped<NarrationAudioQueries>();
        services.AddScoped<NarrationPlaybackService>();
        services.AddScoped<NarrationPlaybackQueries>();
        services.AddScoped<NarrationAnalyticsQueries>();
        services.AddScoped<SearchAnalyticsQueries>();

        services.AddScoped<IExplorationApi, ExplorationApi>();

        return services;
    }
}
