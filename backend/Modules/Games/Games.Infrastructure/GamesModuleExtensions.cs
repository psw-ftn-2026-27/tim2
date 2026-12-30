using Games.Application;
using Games.Application.ChallengeOverview;
using Games.Application.Challenges;
using Games.Application.ClubRegistration;
using Games.Application.LocationChallengeAttempts;
using Games.Application.LocationChallengeLifecycle;
using Games.Application.LocationChallengeManagement;
using Games.Application.LocationChallenges;
using Games.Application.LocationChallengeSolving;
using Games.Application.NearbyChallenges;
using Games.Application.PeakChallengeManagement;
using Games.Application.PeakConquestBrowsing;
using Games.Application.PeakConquestLifecycle;
using Games.Application.PeakConquestManagement;
using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Application.PeakConquestSolving;
using Games.Application.PersonalGoals;
using Games.Application.QuizAttempts;
using Games.Application.QuizLifecycle;
using Games.Application.QuizManagement;
using Games.Application.Quizzes;
using Games.Application.QuizSolving;
using Games.Application.RegistrationViewing;
using Games.Application.SocialChallengeLifecycle;
using Games.Application.SocialChallengeManagement;
using Games.Application.SocialChallengeRuns;
using Games.Application.SocialChallenges;
using Games.Application.TraitorGameLeaving;
using Games.Application.TraitorGameOffering;
using Games.Application.TraitorGamePlaying;
using Games.Application.TraitorGames;
using Games.Application.TraitorGameStatisticsViewing;
using Games.Application.TraitorGameVoting;
using Games.Application.TraitorPointLocking;
using Games.Application.TraitorTaskSolving;
using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHuntBadges;
using Games.Application.TreasureHuntLeaderboard;
using Games.Application.TreasureHuntLifecycle;
using Games.Application.TreasureHuntManagement;
using Games.Application.TreasureHunts;
using Games.Application.TreasureHuntSolving;
using Games.Application.XpHistory;
using Games.Domain.LocationChallengeAttempts;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PersonalGoals;
using Games.Application.SocialChallengeSolving;
using Games.Domain.QuizAttempts;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.TraitorGames;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHuntBadges;
using Games.Infrastructure.Persistence;
using Games.Infrastructure.Persistence.Challenges;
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
using Games.Infrastructure.Persistence.XpHistory;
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

        AddRepositories(services);
        AddServices(services);
        AddQueries(services);

        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<ISocialChallengeRepository, SocialChallengeRepository>();
        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddScoped<ILocationChallengeRepository, LocationChallengeRepository>();
        services.AddScoped<IQuizAttemptRepository, QuizAttemptRepository>();
        services.AddScoped<ILocationChallengeAttemptRepository, LocationChallengeAttemptRepository>();
        services.AddScoped<ISocialChallengeRunRepository, SocialChallengeRunRepository>();
        services.AddScoped<ITreasureHuntRepository, TreasureHuntRepository>();
        services.AddScoped<ITreasureHuntAttemptRepository, TreasureHuntAttemptRepository>();
        services.AddScoped<IPersonalGoalRepository, PersonalGoalRepository>();
        services.AddScoped<ITreasureHuntBadgeRepository, TreasureHuntBadgeRepository>();
        services.AddScoped<ITraitorGameRepository, TraitorGameRepository>();
        services.AddScoped<IPeakConquestRepository, PeakConquestRepository>();
        services.AddScoped<IPeakConquestRegistrationRepository, PeakConquestRegistrationRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<GamesDbContext>());
        services.AddScoped<IQuizReadRepository, QuizReadRepository>();
        services.AddScoped<ILocationChallengeReadRepository, LocationChallengeReadRepository>();
        services.AddScoped<ISocialChallengeReadRepository, SocialChallengeReadRepository>();
        services.AddScoped<IChallengeReadRepository, ChallengeReadRepository>();
        services.AddScoped<NearbySocialChallengeReader>();
        services.AddScoped<NearbyTreasureHuntReader>();
        services.AddScoped<INearbyChallengeReadRepository, NearbyChallengeReadRepository>();
        services.AddScoped<IXpHistoryReadRepository, XpHistoryReadRepository>();
        services.AddScoped<IQuizAttemptReadRepository, QuizAttemptReadRepository>();
        services.AddScoped<ILocationChallengeAttemptReadRepository, LocationChallengeAttemptReadRepository>();
        services.AddScoped<ISocialChallengeRunReadRepository, SocialChallengeRunReadRepository>();
        services.AddScoped<ITreasureHuntReadRepository, TreasureHuntReadRepository>();
        services.AddScoped<ITreasureHuntAttemptReadRepository, TreasureHuntAttemptReadRepository>();
        services.AddScoped<ITreasureHuntBadgeReadRepository, TreasureHuntBadgeReadRepository>();
        services.AddScoped<ITraitorGameReadRepository, TraitorGameReadRepository>();
        services.AddScoped<IPeakConquestReadRepository, PeakConquestReadRepository>();
        services.AddScoped<IPeakConquestRegistrationReadRepository, PeakConquestRegistrationReadRepository>();
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddScoped<QuizSolver>();
        services.AddScoped<LocationChallengeSolver>();
        services.AddScoped<LocationChallengeRemover>();
        services.AddScoped<SocialChallengeSolver>();
        services.AddScoped<TreasureHuntSolver>();
        services.AddScoped<TreasureHuntArchiver>();
        services.AddScoped<TreasureHuntBadgeAwarder>();
        services.AddScoped<XpGainCollector>();
        services.AddScoped<GoalPlanner>();
        services.AddScoped<GoalStatisticsCalculator>();
        services.AddScoped<TraitorGameOrganizer>();
        services.AddScoped<TraitorTaskSolver>();
        services.AddScoped<TraitorPointLocker>();
        services.AddScoped<TraitorGameStatisticsCalculator>();
        services.AddScoped<PeakConquestRegistrar>();
        services.AddScoped<PeakConquestRemover>();
        services.AddScoped<PeakChallengeSolver>();
        services.AddScoped<SocialChallengeManagementService>();
        services.AddScoped<SocialChallengeLifecycleService>();
        services.AddScoped<QuizManagementService>();
        services.AddScoped<QuizLifecycleService>();
        services.AddScoped<LocationChallengeManagementService>();
        services.AddScoped<LocationChallengeLifecycleService>();
        services.AddScoped<QuizSolvingService>();
        services.AddScoped<LocationChallengeSolvingService>();
        services.AddScoped<SocialChallengeSolvingService>();
        services.AddScoped<TreasureHuntManagementService>();
        services.AddScoped<TreasureHuntLifecycleService>();
        services.AddScoped<TreasureHuntSolvingService>();
        services.AddScoped<PersonalGoalsService>();
        services.AddScoped<TraitorGameOfferingService>();
        services.AddScoped<TraitorTaskSolvingService>();
        services.AddScoped<TraitorGameVotingService>();
        services.AddScoped<TraitorPointLockingService>();
        services.AddScoped<TraitorGameLeavingService>();
        services.AddScoped<PeakConquestManagementService>();
        services.AddScoped<PeakChallengeManagementService>();
        services.AddScoped<PeakConquestLifecycleService>();
        services.AddScoped<ClubRegistrationService>();
        services.AddScoped<PeakConquestSolvingService>();
    }

    private static void AddQueries(IServiceCollection services)
    {
        services.AddScoped<QuizManagementQueries>();
        services.AddScoped<LocationChallengeManagementQueries>();
        services.AddScoped<SocialChallengeManagementQueries>();
        services.AddScoped<ChallengeOverviewQueries>();
        services.AddScoped<NearbyChallengesQueries>();
        services.AddScoped<QuizSolvingQueries>();
        services.AddScoped<LocationChallengeSolvingQueries>();
        services.AddScoped<SocialChallengeSolvingQueries>();
        services.AddScoped<TreasureHuntManagementQueries>();
        services.AddScoped<TreasureHuntSolvingQueries>();
        services.AddScoped<TreasureHuntLeaderboardQueries>();
        services.AddScoped<XpHistoryQueries>();
        services.AddScoped<PersonalGoalsQueries>();
        services.AddScoped<TreasureHuntBadgesQueries>();
        services.AddScoped<TraitorGameOfferingQueries>();
        services.AddScoped<TraitorGamePlayingQueries>();
        services.AddScoped<TraitorTaskSolvingQueries>();
        services.AddScoped<TraitorGameVotingQueries>();
        services.AddScoped<TraitorGameStatisticsViewingQueries>();
        services.AddScoped<TraitorPointLockingQueries>();
        services.AddScoped<PeakConquestManagementQueries>();
        services.AddScoped<PeakConquestBrowsingQueries>();
        services.AddScoped<ClubRegistrationQueries>();
        services.AddScoped<RegistrationViewingQueries>();
    }
}
