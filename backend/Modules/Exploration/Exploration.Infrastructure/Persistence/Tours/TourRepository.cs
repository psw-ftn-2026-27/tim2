using Exploration.Application.Tours;
using Exploration.Domain.Regions;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Tours;

internal sealed class TourRepository : ITourRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Tour?> GetByIdAsync(Guid id)
    {
        return _dbContext.Tours.FirstOrDefaultAsync(tour => tour.Id == id);
    }

    public Task<List<Tour>> GetAllBySourceSurveyAsync(Guid surveyId)
    {
        return _dbContext.Tours.Where(tour => tour.SourceSurveyId == surveyId).ToListAsync();
    }

    public Task<List<Tour>> GetByIdsAsync(IReadOnlyList<Guid> ids)
    {
        return _dbContext.Tours.Where(tour => ids.Contains(tour.Id)).ToListAsync();
    }

    public Task<List<Tour>> GetAllPublishedByFirstKeyPointAsync(RegionArea area)
    {
        var published = _dbContext.Tours.Where(tour => tour.Status == TourStatus.Published);

        return TourSearchFilters.ByFirstKeyPoint(published, area).ToListAsync();
    }

    public void Add(Tour tour)
    {
        _dbContext.Tours.Add(tour);
    }
}
