using Games.Application;
using Games.Domain.Badges;
using Games.Domain.DistrictParticipants;
using Games.Domain.Districts;
using Games.Domain.Duels;
using Games.Domain.Experience;
using Games.Domain.PersonalGoals;
using Games.Domain.LocationChallenges;
using Games.Domain.QuizAttempts;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Games.Infrastructure.Persistence.Badges;
using Games.Infrastructure.Persistence.DistrictParticipants;
using Games.Infrastructure.Persistence.Districts;
using Games.Infrastructure.Persistence.Duels;
using Games.Infrastructure.Persistence.Experience;
using Games.Infrastructure.Persistence.PersonalGoals;
using Games.Infrastructure.Persistence.QuizAttempts;
using Games.Infrastructure.Persistence.SocialChallengeRuns;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.TreasureHuntAttempts;
using Games.Infrastructure.Persistence.TreasureHunts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence;

internal sealed class GamesDbContext : DbContext, IUnitOfWork
{
    public GamesDbContext(DbContextOptions<GamesDbContext> options) : base(options) { }

    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<LocationChallenge> LocationChallenges => Set<LocationChallenge>();
    public DbSet<LocationChallengeAttempt> LocationChallengeAttempts => Set<LocationChallengeAttempt>();
    public DbSet<SocialChallenge> SocialChallenges => Set<SocialChallenge>();
    public DbSet<SocialChallengeRun> SocialChallengeRuns => Set<SocialChallengeRun>();
    public DbSet<EarnedXp> XpAwards => Set<EarnedXp>();
    public DbSet<PersonalGoal> PersonalGoals => Set<PersonalGoal>();
    public DbSet<TreasureHunt> TreasureHunts => Set<TreasureHunt>();
    public DbSet<TreasureHuntAttempt> TreasureHuntAttempts => Set<TreasureHuntAttempt>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<DistrictParticipant> DistrictParticipants => Set<DistrictParticipant>();
    public DbSet<Duel> Duels => Set<Duel>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("games");
        builder.ConfigureQuizzes();
        builder.ConfigureQuizAttempts();
        builder.ConfigureLocationChallenges();
        builder.ConfigureLocationChallengeAttempts();
        builder.ConfigureSocialChallenges();
        builder.ConfigureSocialChallengeRuns();
        builder.ConfigureEarnedXps();
        builder.ConfigurePersonalGoals();
        builder.ConfigureTreasureHunts();
        builder.ConfigureTreasureHuntAttempts();
        builder.ConfigureBadges();
        builder.ConfigureDistricts();
        builder.ConfigureDistrictParticipants();
        builder.ConfigureDuels();
    }
}
