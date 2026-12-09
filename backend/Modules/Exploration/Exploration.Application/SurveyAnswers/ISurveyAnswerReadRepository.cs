using Exploration.Application.SurveyAnswering;

namespace Exploration.Application.SurveyAnswers;

public interface ISurveyAnswerReadRepository
{
    Task<SurveyAnswerDto?> GetForPublishedSurveyAsync(Guid surveyId, Guid touristId);
}
