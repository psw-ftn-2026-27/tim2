using Exploration.Application.SurveyAnswering;
using Exploration.Application.SurveyManagement;
using Exploration.Application.Surveys;
using Exploration.Domain.Surveys;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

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

    public async Task<PageResult<PublishedSurveyDto>> GetPublishedAsync(Guid touristId, int page, int pageSize)
    {
        var published = _dbContext.Surveys.Where(survey => survey.Status == SurveyStatus.Published);

        var totalCount = await published.CountAsync();
        var items = await published
            .OrderBy(survey => survey.Name)
            .ThenBy(survey => survey.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(survey => new PublishedSurveyDto(
                survey.Id,
                survey.Name,
                survey.Description,
                _dbContext.SurveyAnswers.Any(answer => answer.SurveyId == survey.Id && answer.TouristId == touristId)))
            .ToListAsync();

        return new PageResult<PublishedSurveyDto>(items, totalCount);
    }
}
