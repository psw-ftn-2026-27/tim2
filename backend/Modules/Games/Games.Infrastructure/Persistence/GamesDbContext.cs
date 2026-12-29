using Games.Application;
using Games.Domain.LocationChallengeAttempts;
using Games.Domain.LocationChallenges;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Domain.PersonalGoals;
using Games.Domain.QuizAttempts;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Games.Domain.TraitorGames;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHuntBadges;
using Games.Domain.TreasureHunts;
using Games.Infrastructure.Persistence.LocationChallengeAttempts;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.PeakConquestRegistrations;
using Games.Infrastructure.Persistence.PeakConquests;
using Games.Infrastructure.Persistence.PersonalGoals;
using Games.Infrastructure.Persistence.QuizAttempts;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.SocialChallengeRuns;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.TraitorGames;
using Games.Infrastructure.Persistence.TreasureHuntAttempts;
using Games.Infrastructure.Persistence.TreasureHuntBadges;
using Games.Infrastructure.Persistence.TreasureHunts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence;

internal sealed class GamesDbContext : DbContext, IUnitOfWork
{
    public GamesDbContext(DbContextOptions<GamesDbContext> options) : base(options) { }

    public DbSet<SocialChallenge> SocialChallenges => Set<SocialChallenge>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<LocationChallenge> LocationChallenges => Set<LocationChallenge>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<LocationChallengeAttempt> LocationChallengeAttempts => Set<LocationChallengeAttempt>();
    public DbSet<SocialChallengeRun> SocialChallengeRuns => Set<SocialChallengeRun>();
    public DbSet<TreasureHunt> TreasureHunts => Set<TreasureHunt>();
    public DbSet<TreasureHuntAttempt> TreasureHuntAttempts => Set<TreasureHuntAttempt>();
    public DbSet<PersonalGoal> PersonalGoals => Set<PersonalGoal>();
    public DbSet<TreasureHuntBadge> TreasureHuntBadges => Set<TreasureHuntBadge>();
    public DbSet<TraitorGame> TraitorGames => Set<TraitorGame>();
    public DbSet<PeakConquest> PeakConquests => Set<PeakConquest>();
    public DbSet<PeakConquestRegistration> PeakConquestRegistrations => Set<PeakConquestRegistration>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("games");
        builder.ConfigureSocialChallenges();
        builder.ConfigureQuizzes();
        builder.ConfigureLocationChallenges();
        builder.ConfigureQuizAttempts();
        builder.ConfigureLocationChallengeAttempts();
        builder.ConfigureSocialChallengeRuns();
        builder.ConfigureTreasureHunts();
        builder.ConfigureTreasureHuntAttempts();
        builder.ConfigurePersonalGoals();
        builder.ConfigureTreasureHuntBadges();
        builder.ConfigureTraitorGames();
        builder.ConfigurePeakConquests();
        builder.ConfigurePeakConquestRegistrations();
    }
}
