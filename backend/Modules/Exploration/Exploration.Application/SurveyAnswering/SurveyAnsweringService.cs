using Exploration.Application.SurveyAnswers;
using Exploration.Application.Surveys;
using Exploration.Domain.Locations;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Surveys;
using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.SurveyAnswering;

public sealed class SurveyAnsweringService
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly ISurveyAnswerRepository _answerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public SurveyAnsweringService(
        ISurveyRepository surveyRepository,
        ISurveyAnswerRepository answerRepository,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _surveyRepository = surveyRepository;
        _answerRepository = answerRepository;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task SaveAsync(Guid touristId, Guid surveyId, SurveyAnswerDto dto)
    {
        var survey = await GetSurveyAsync(surveyId);
        survey.EnsureAcceptsAnswers();

        var choices = new AnswerChoices(dto.Difficulties, dto.Tags, new Location(dto.Latitude, dto.Longitude), dto.Transport);
        var answer = await _answerRepository.GetBySurveyAndTouristAsync(surveyId, touristId);

        var shouldNotifyAuthor = false;
        if (answer is null)
        {
            // The new answer is not saved yet, so it is added to the count.
            var answerCount = await _answerRepository.CountBySurveyAsync(surveyId) + 1;
            _answerRepository.Add(new SurveyAnswer(surveyId, touristId, choices));
            shouldNotifyAuthor = survey.AnnounceSuggestion(answerCount);
        }
        else
        {
            answer.Change(choices);
        }

        await _unitOfWork.SaveChangesAsync();

        if (shouldNotifyAuthor)
        {
            await _notificationsApi.SendAsync(
                survey.AuthorId,
                NotificationType.SurveyRecommendation,
                "Tour suggestion available",
                $"Your survey {survey.Name} has enough answers for a tour suggestion.",
                $"/exploration/surveys/{survey.Id}/results");
        }
    }

    public async Task DeleteAsync(Guid touristId, Guid surveyId)
    {
        var survey = await GetSurveyAsync(surveyId);
        survey.EnsureAcceptsAnswers();

        var answer = await _answerRepository.GetBySurveyAndTouristAsync(surveyId, touristId);
        if (answer is null)
        {
            throw new NotFoundException($"The tourist has no answer to survey {surveyId}.");
        }

        _answerRepository.Remove(answer);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Survey> GetSurveyAsync(Guid surveyId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
        return survey;
    }
}
