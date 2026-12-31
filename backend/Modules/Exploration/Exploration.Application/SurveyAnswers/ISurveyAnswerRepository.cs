using Exploration.Domain.SurveyAnswers;

namespace Exploration.Application.SurveyAnswers;

public interface ISurveyAnswerRepository
{
    Task<SurveyAnswer?> GetBySurveyAndTouristAsync(Guid surveyId, Guid touristId);
    Task<List<SurveyAnswer>> GetAllBySurveyAsync(Guid surveyId);
    Task<int> CountBySurveyAsync(Guid surveyId);
    void Add(SurveyAnswer answer);
    void Remove(SurveyAnswer answer);
    void RemoveRange(List<SurveyAnswer> answers);
}
