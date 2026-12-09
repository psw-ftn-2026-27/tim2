using Exploration.Application.SurveyAnswering;
using Exploration.Application.SurveyManagement;
using Shared.Domain;

namespace Exploration.Application.Surveys;

public interface ISurveyReadRepository
{
    Task<List<SurveyDto>> GetByAuthorAsync(Guid authorId);
    Task<PageResult<PublishedSurveyDto>> GetPublishedAsync(Guid touristId, int page, int pageSize);
}
