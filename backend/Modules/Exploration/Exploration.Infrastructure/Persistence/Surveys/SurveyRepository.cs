using Exploration.Application.Surveys;
using Exploration.Domain.Surveys;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Surveys;

internal sealed class SurveyRepository : ISurveyRepository
{
    private readonly ExplorationDbContext _dbContext;

    public SurveyRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Survey?> GetByIdAsync(Guid id)
    {
        return _dbContext.Surveys.FirstOrDefaultAsync(survey => survey.Id == id);
    }

    public void Add(Survey survey)
    {
        _dbContext.Surveys.Add(survey);
    }

    public void Remove(Survey survey)
    {
        _dbContext.Surveys.Remove(survey);
    }
}
