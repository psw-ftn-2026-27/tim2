using Exploration.Application.SurveyAnswering;
using Exploration.Application.SurveyAnswers;
using Exploration.Domain.Surveys;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.SurveyAnswers;

internal sealed class SurveyAnswerReadRepository : ISurveyAnswerReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public SurveyAnswerReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // An answer is shown only while its survey is published, the same as it is given and changed.
    public Task<SurveyAnswerDto?> GetForPublishedSurveyAsync(Guid surveyId, Guid touristId)
    {
        return _dbContext.SurveyAnswers
            .Where(answer => answer.SurveyId == surveyId && answer.TouristId == touristId)
            .Where(answer => _dbContext.Surveys.Any(survey => survey.Id == answer.SurveyId && survey.Status == SurveyStatus.Published))
            .Select(answer => new SurveyAnswerDto(
                answer.Choices.Difficulties,
                answer.Choices.Tags,
                answer.Choices.Location.Latitude,
                answer.Choices.Location.Longitude,
                answer.Choices.Transport))
            .FirstOrDefaultAsync();
    }
}
