using Exploration.Domain.Surveys;

namespace Exploration.Application.Surveys;

public interface ISurveyRepository
{
    Task<Survey?> GetByIdAsync(Guid id);
    void Add(Survey survey);
    void Remove(Survey survey);
}
