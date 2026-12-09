using Exploration.Application.SurveyManagement;
using Exploration.Application.Surveys;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Surveys;

internal sealed class SurveyReadRepository : ISurveyReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public SurveyReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<SurveyDto>> GetByAuthorAsync(Guid authorId)
    {
        return _dbContext.Surveys
            .Where(survey => survey.AuthorId == authorId)
            .Select(survey => new SurveyDto(survey.Id, survey.Name, survey.Description, survey.Status))
            .ToListAsync();
    }
}
