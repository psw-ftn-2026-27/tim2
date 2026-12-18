using Exploration.Application.SurveyAnswers;
using Exploration.Application.Surveys;
using Shared.Domain;

namespace Exploration.Application.SurveyAnswering;

public sealed class SurveyAnsweringQueries
{
    private readonly ISurveyReadRepository _surveyReadRepository;
    private readonly ISurveyAnswerReadRepository _answerReadRepository;

    public SurveyAnsweringQueries(
        ISurveyReadRepository surveyReadRepository,
        ISurveyAnswerReadRepository answerReadRepository)
    {
        _surveyReadRepository = surveyReadRepository;
        _answerReadRepository = answerReadRepository;
    }

    public Task<PageResult<PublishedSurveyDto>> GetPublishedAsync(Guid touristId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _surveyReadRepository.GetPublishedAsync(touristId, page, pageSize);
    }

    public Task<SurveyAnswerDto?> GetMineAsync(Guid touristId, Guid surveyId)
    {
        return _answerReadRepository.GetForPublishedSurveyAsync(surveyId, touristId);
    }
}
