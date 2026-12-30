using Exploration.Application.SurveyAnswers;
using Exploration.Domain.SurveyAnswers;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.SurveyAnswers;

internal sealed class SurveyAnswerRepository : ISurveyAnswerRepository
{
    private readonly ExplorationDbContext _dbContext;

    public SurveyAnswerRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<SurveyAnswer?> GetBySurveyAndTouristAsync(Guid surveyId, Guid touristId)
    {
        return _dbContext.SurveyAnswers.FirstOrDefaultAsync(answer => answer.SurveyId == surveyId && answer.TouristId == touristId);
    }

    public Task<List<SurveyAnswer>> GetAllBySurveyAsync(Guid surveyId)
    {
        return _dbContext.SurveyAnswers.Where(answer => answer.SurveyId == surveyId).ToListAsync();
    }

    public Task<int> CountBySurveyAsync(Guid surveyId)
    {
        return _dbContext.SurveyAnswers.CountAsync(answer => answer.SurveyId == surveyId);
    }

    public void Add(SurveyAnswer answer)
    {
        _dbContext.SurveyAnswers.Add(answer);
    }

    public void Remove(SurveyAnswer answer)
    {
        _dbContext.SurveyAnswers.Remove(answer);
    }

    public void RemoveRange(List<SurveyAnswer> answers)
    {
        _dbContext.SurveyAnswers.RemoveRange(answers);
    }
}
