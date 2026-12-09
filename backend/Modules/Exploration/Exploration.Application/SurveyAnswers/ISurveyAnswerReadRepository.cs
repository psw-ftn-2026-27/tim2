namespace Exploration.Application.SurveyAnswers;

public interface ISurveyAnswerReadRepository
{
    Task<SurveyAnswerDto?> GetForPublishedSurveyAsync(Guid surveyId, Guid touristId);
    Task<List<SurveyAnswerDto>> GetAllBySurveyAsync(Guid surveyId);
}
