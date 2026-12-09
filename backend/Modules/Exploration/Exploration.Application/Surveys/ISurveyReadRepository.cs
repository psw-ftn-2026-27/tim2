using Exploration.Application.SurveyManagement;

namespace Exploration.Application.Surveys;

public interface ISurveyReadRepository
{
    Task<List<SurveyDto>> GetByAuthorAsync(Guid authorId);
}
