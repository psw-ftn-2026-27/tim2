using Exploration.Application;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Application.PreferredRegionManagement;
using Exploration.Application.RegionOfferOverview;
using Exploration.Application.Regions;
using Exploration.Application.SurveyAnswering;
using Exploration.Application.SurveyAnswers;
using Exploration.Application.SurveyManagement;
using Exploration.Application.SurveyResults;
using Exploration.Application.Surveys;
using Exploration.Application.TourAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.TourExecution;
using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Application.TourLocationSearchRecording;
using Exploration.Application.TourLocationSearchRecords;
using Exploration.Application.TourPreferenceSetting;
using Exploration.Application.TourPreferences;
using Exploration.Application.TourPublishing;
using Exploration.Application.TourReviewing;
using Exploration.Application.TourReviews;
using Exploration.Application.TourSessionHistory;
using Exploration.Application.TourSessions;
using Exploration.Application.TourStatistics;
using Exploration.Application.Tours;
using Exploration.Contracts;
using Exploration.Domain.Regions;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Surveys;
using Exploration.Domain.TourPreferences;
using Exploration.Domain.TourReviews;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Infrastructure.Persistence.Regions;
using Exploration.Infrastructure.Persistence.SurveyAnswers;
using Exploration.Infrastructure.Persistence.Surveys;
using Exploration.Infrastructure.Persistence.TourLocationSearchRecords;
using Exploration.Infrastructure.Persistence.TourPreferences;
using Exploration.Infrastructure.Persistence.TourReviews;
using Exploration.Infrastructure.Persistence.TourSessions;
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

        AddRepositories(services);
        AddServices(services);
        AddQueries(services);

        services.AddScoped<IExplorationApi, ExplorationApi>();

        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<ITourRepository, TourRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ExplorationDbContext>());
        services.AddScoped<ITourReadRepository, TourReadRepository>();
        services.AddScoped<ITourPreferenceRepository, TourPreferenceRepository>();
        services.AddScoped<ITourPreferenceReadRepository, TourPreferenceReadRepository>();
        services.AddScoped<ITourLocationSearchRecordRepository, TourLocationSearchRecordRepository>();
        services.AddScoped<ITourLocationSearchRecordReadRepository, TourLocationSearchRecordReadRepository>();
        services.AddScoped<ITourSessionRepository, TourSessionRepository>();
        services.AddScoped<ITourSessionReadRepository, TourSessionReadRepository>();
        services.AddScoped<ISurveyRepository, SurveyRepository>();
        services.AddScoped<ISurveyReadRepository, SurveyReadRepository>();
        services.AddScoped<ISurveyAnswerRepository, SurveyAnswerRepository>();
        services.AddScoped<ISurveyAnswerReadRepository, SurveyAnswerReadRepository>();
        services.AddScoped<ITourReviewRepository, TourReviewRepository>();
        services.AddScoped<ITourReviewReadRepository, TourReviewReadRepository>();
        services.AddScoped<IPreferredRegionsRepository, PreferredRegionsRepository>();
        services.AddScoped<IPreferredRegionsReadRepository, PreferredRegionsReadRepository>();
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddScoped<TourStarting>();
        services.AddScoped<KeyPointArrival>();
        services.AddScoped<SurveyResultsCalculator>();
        services.AddScoped<SurveyRemover>();
        services.AddScoped<TourReviewWriting>();
        services.AddScoped<TourPreferenceMatcher>();
        services.AddScoped<RegionOfferCalculator>();
        services.AddScoped<TourRecommender>();
        services.AddScoped<TourAuthoringService>();
        services.AddScoped<TourPublishingService>();
        services.AddScoped<KeyPointAuthoringService>();
        services.AddScoped<TourPreferenceSettingService>();
        services.AddScoped<TourLocationSearchRecordingService>();
        services.AddScoped<TourExecutionService>();
        services.AddScoped<SurveyManagementService>();
        services.AddScoped<SurveyAnsweringService>();
        services.AddScoped<TourReviewingService>();
        services.AddScoped<PreferredRegionManagementService>();
    }

    private static void AddQueries(IServiceCollection services)
    {
        services.AddScoped<TourAuthoringQueries>();
        services.AddScoped<KeyPointAuthoringQueries>();
        services.AddScoped<TourBrowsingQueries>();
        services.AddScoped<TourPreferenceSettingQueries>();
        services.AddScoped<TourExecutionQueries>();
        services.AddScoped<TourStatisticsQueries>();
        services.AddScoped<TourLocationSearchAnalyticsQueries>();
        services.AddScoped<SurveyManagementQueries>();
        services.AddScoped<SurveyAnsweringQueries>();
        services.AddScoped<SurveyResultsQueries>();
        services.AddScoped<TourReviewingQueries>();
        services.AddScoped<TourSessionHistoryQueries>();
        services.AddScoped<PreferredRegionManagementQueries>();
        services.AddScoped<RegionOfferOverviewQueries>();
    }
}
