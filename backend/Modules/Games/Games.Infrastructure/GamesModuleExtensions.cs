using System.Globalization;
using Games.Application;
using Games.Application.Badges;
using Games.Application.DistrictAuthoring;
using Games.Application.DistrictBrowsing;
using Games.Application.DistrictParticipants;
using Games.Application.DistrictParticipation;
using Games.Application.Districts;
using Games.Application.DuelPlaying;
using Games.Application.DuelRivalry;
using Games.Application.Duels;
using Games.Application.Experience;
using Games.Application.Goals;
using Games.Application.LocationChallengeAuthoring;
using Games.Application.LocationChallengeBrowsing;
using Games.Application.LocationChallengePlaying;
using Games.Application.PlayerExperience;
using Games.Application.LocationChallenges;
using Games.Application.QuizAttempts;
using Games.Application.QuizAuthoring;
using Games.Application.QuizLifecycle;
using Games.Application.QuizSolving;
using Games.Application.Quizzes;
using Games.Domain.QuizAttempts;
using Games.Application.SocialChallengePlaying;
using Games.Application.SocialChallengePreparation;
using Games.Application.SocialChallengeRuns;
using Games.Application.SocialChallenges;
using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHuntAuthoring;
using Games.Application.TreasureHuntLifecycle;
using Games.Application.TreasureHuntPlaying;
using Games.Application.TreasureHunts;
using Games.Contracts;
using Games.Domain.Duels;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Games.Infrastructure.Persistence;
using Games.Infrastructure.Persistence.Badges;
using Games.Infrastructure.Persistence.Districts;
using Games.Infrastructure.Persistence.DistrictParticipants;
using Games.Infrastructure.Persistence.Duels;
using Games.Infrastructure.Persistence.Experience;
using Games.Infrastructure.Persistence.PersonalGoals;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.QuizAttempts;
using Games.Infrastructure.Persistence.SocialChallengeRuns;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.TreasureHuntAttempts;
using Games.Infrastructure.Persistence.TreasureHunts;
using Jobs.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Games.Infrastructure;

public static class GamesModuleExtensions
{
    public static IServiceCollection AddGamesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<GamesDbContext>(configuration, "games");
        services.AddHostedService<GamesModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<GamesMapperProfile>());
        services.AddScoped<IGamesApi, GamesApi>();

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<GamesDbContext>());
        services.AddScoped<IEarnedXpRepository, EarnedXpRepository>();
        services.AddScoped<IEarnedXpReadRepository, EarnedXpReadRepository>();
        services.AddScoped<PlayerExperienceQueries>();
        services.AddScoped<XpRecordingService>();
        services.AddScoped<IPersonalGoalRepository, PersonalGoalRepository>();
        services.AddScoped<IPersonalGoalReadRepository, PersonalGoalReadRepository>();
        services.AddScoped<GoalsService>();
        services.AddScoped<GoalsQueries>();
        services.AddScoped<IJobHandler, GoalExpirationHandler>();
        services.AddScoped<IJobHandler, LegacyGoalExpirationHandler>();
        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddScoped<IQuizReadRepository, QuizReadRepository>();

        services.AddScoped<QuizAuthoringService>();
        services.AddScoped<QuizAuthoringQueries>();
        services.AddScoped<QuizLifecycleService>();

        services.AddScoped<IQuizAttemptRepository, QuizAttemptRepository>();
        services.AddScoped<QuizAnswering>();
        services.AddScoped<QuizSolvingService>();
        services.AddScoped<QuizSolvingQueries>();

        services.AddScoped<ILocationChallengeRepository, LocationChallengeRepository>();
        services.AddScoped<ILocationChallengeAttemptRepository, LocationChallengeAttemptRepository>();
        services.AddScoped<ILocationChallengePlayReadRepository, LocationChallengePlayReadRepository>();
        services.AddScoped<ILocationChallengeReadRepository, LocationChallengeReadRepository>();
        services.AddScoped<LocationChallengeAuthoringService>();
        services.AddScoped<LocationChallengeAuthoringQueries>();
        services.AddScoped<LocationChallengeBrowsingQueries>();
        services.AddScoped<LocationChallengePlayingService>();
        services.AddScoped<LocationChallengePlayingQueries>();
        services.AddSingleton(provider =>
        {
            var activationDistance = provider.GetRequiredService<IConfiguration>()
                ["Games:LocationChallenges:ActivationDistanceInMeters"];
            return new LocationChallengeActivation(string.IsNullOrWhiteSpace(activationDistance)
                ? null
                : double.Parse(activationDistance, NumberStyles.Float, CultureInfo.InvariantCulture));
        });

        services.AddScoped<ISocialChallengeRepository, SocialChallengeRepository>();
        services.AddScoped<ISocialChallengeReadRepository, SocialChallengeReadRepository>();
        services.AddScoped<SocialChallengePreparationService>();
        services.AddScoped<SocialChallengePreparationQueries>();

        services.AddScoped<ISocialChallengeRunRepository, SocialChallengeRunRepository>();
        services.AddScoped<SocialChallengeJoining>();
        services.AddScoped<SocialChallengePlayingService>();
        services.AddScoped<SocialChallengePlayingQueries>();

        services.AddScoped<ITreasureHuntRepository, TreasureHuntRepository>();
        services.AddScoped<ITreasureHuntReadRepository, TreasureHuntReadRepository>();
        services.AddScoped<TreasureHuntAuthoringService>();
        services.AddScoped<TreasureHuntAuthoringQueries>();
        services.AddScoped<HuntArchiving>();
        services.AddScoped<TreasureHuntLifecycleService>();

        services.AddScoped<ITreasureHuntAttemptRepository, TreasureHuntAttemptRepository>();
        services.AddScoped<ITreasureHuntAttemptReadRepository, TreasureHuntAttemptReadRepository>();
        services.AddScoped<HuntStarting>();
        services.AddScoped<TreasureHuntPlayingService>();
        services.AddScoped<TreasureHuntPlayingQueries>();
        services.AddScoped<IJobHandler, TreasureHuntDeadlineHandler>();

        services.AddScoped<IBadgeRepository, BadgeRepository>();
        services.AddScoped<IBadgeReadRepository, BadgeReadRepository>();
        services.AddScoped<IDistrictRepository, DistrictRepository>();
        services.AddScoped<IDistrictReadRepository, DistrictReadRepository>();
        services.AddScoped<DistrictAuthoringService>();
        services.AddScoped<DistrictAuthoringQueries>();
        services.AddScoped<DistrictBrowsingQueries>();
        services.AddScoped<IDistrictParticipantRepository, DistrictParticipantRepository>();
        services.AddScoped<IDistrictParticipantReadRepository, DistrictParticipantReadRepository>();
        services.AddScoped<DistrictParticipationService>();
        services.AddScoped<DistrictChallengeCatalog>();
        services.AddScoped<DistrictScoringService>();
        services.AddScoped<DistrictDefenseService>();
        services.AddScoped<IJobHandler, DistrictDefenseHandler>();

        services.AddScoped<IDuelRepository, DuelRepository>();
        services.AddScoped<DuelOpening>();
        services.AddScoped<DuelPlayingService>();
        services.AddScoped<DuelPlayingQueries>();
        services.AddScoped<RivalryCalculator>();
        services.AddScoped<DuelRivalryQueries>();

        return services;
    }
}
