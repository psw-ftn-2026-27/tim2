using Exploration.Domain.Regions;
using Exploration.Domain.Tours;

namespace Exploration.Application.Tours;

public interface ITourRepository
{
    Task<Tour?> GetByIdAsync(Guid id);
    Task<List<Tour>> GetAllBySourceSurveyAsync(Guid surveyId);
    Task<List<Tour>> GetByIdsAsync(IReadOnlyList<Guid> ids);
    Task<List<Tour>> GetAllPublishedByFirstKeyPointAsync(RegionArea area);
    void Add(Tour tour);
}
