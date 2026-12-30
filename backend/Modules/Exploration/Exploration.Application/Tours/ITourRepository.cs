using Exploration.Domain.Tours;

namespace Exploration.Application.Tours;

public interface ITourRepository
{
    Task<Tour?> GetByIdAsync(Guid id);
    Task<List<Tour>> GetAllBySourceSurveyAsync(Guid surveyId);
    Task<List<Tour>> GetAllCreatedFromZonesAsync();
    void Add(Tour tour);
}
