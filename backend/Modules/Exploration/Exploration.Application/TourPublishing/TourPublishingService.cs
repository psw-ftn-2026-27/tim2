using Exploration.Application.Regions;
using Exploration.Application.SurveyAnswers;
using Exploration.Application.TourPreferences;
using Exploration.Application.Tours;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Tours;
using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourPublishing;

public sealed class TourPublishingService
{
    private readonly ITourRepository _tourRepository;
    private readonly ITourPreferenceRepository _preferenceRepository;
    private readonly ISurveyAnswerRepository _answerRepository;
    private readonly IPreferredRegionsRepository _regionsRepository;
    private readonly TourRecommender _tourRecommender;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public TourPublishingService(
        ITourRepository tourRepository,
        ITourPreferenceRepository preferenceRepository,
        ISurveyAnswerRepository answerRepository,
        IPreferredRegionsRepository regionsRepository,
        TourRecommender tourRecommender,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _tourRepository = tourRepository;
        _preferenceRepository = preferenceRepository;
        _answerRepository = answerRepository;
        _regionsRepository = regionsRepository;
        _tourRecommender = tourRecommender;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task PublishAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Publish();

        var preferences = await _preferenceRepository.GetAllByDifficultyAsync(tour.Difficulty);
        var regions = await _regionsRepository.GetAllThatMayContainAsync(tour.GetStart());
        List<SurveyAnswer> answers = tour.SourceSurveyId is null
            ? []
            : await _answerRepository.GetAllBySurveyAsync(tour.SourceSurveyId.Value);
        var recommendations = _tourRecommender.Recommend(tour, preferences, answers, regions);

        await _unitOfWork.SaveChangesAsync();

        foreach (var recommendation in recommendations)
        {
            await _notificationsApi.SendAsync(
                recommendation.TouristId,
                NotificationType.TourPublished,
                "New tour for you",
                $"{tour.Name} was published. {DescribeReasons(recommendation)}",
                $"/exploration/tours/{tour.Id}");
        }
    }

    public async Task ArchiveAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReactivateAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Reactivate();
        await _unitOfWork.SaveChangesAsync();
    }

    private static string DescribeReasons(TourRecommendation recommendation)
    {
        var reasons = new List<string>();
        if (recommendation.MatchesPreferences)
        {
            reasons.Add("matches your preferences");
        }
        if (recommendation.IsFromAnsweredSurvey)
        {
            reasons.Add("comes from a survey you answered");
        }
        if (recommendation.RegionName is not null)
        {
            reasons.Add($"starts in your region {recommendation.RegionName}");
        }

        var listed = reasons.Count == 1
            ? reasons[0]
            : $"{string.Join(", ", reasons.SkipLast(1))} and {reasons[^1]}";
        return $"It {listed}.";
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
