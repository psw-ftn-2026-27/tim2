using Exploration.Application.Surveys;

namespace Exploration.Application.SurveyManagement;

public sealed class SurveyManagementQueries
{
    private readonly ISurveyReadRepository _surveyReadRepository;

    public SurveyManagementQueries(ISurveyReadRepository surveyReadRepository)
    {
        _surveyReadRepository = surveyReadRepository;
    }

    public Task<List<SurveyDto>> GetByAuthorAsync(Guid authorId)
    {
        return _surveyReadRepository.GetByAuthorAsync(authorId);
    }
}
