using Exploration.Application.TourPreferences;
using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourPreferences;

internal sealed class TourPreferenceRepository : ITourPreferenceRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourPreferenceRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourPreference?> GetByTouristIdAsync(Guid touristId)
    {
        return _dbContext.TourPreferences.FirstOrDefaultAsync(preference => preference.TouristId == touristId);
    }

    public Task<List<TourPreference>> GetAllByDifficultyAsync(TourDifficulty difficulty)
    {
        return _dbContext.TourPreferences
            .Where(preference => preference.Criteria.Difficulties.Contains(difficulty))
            .ToListAsync();
    }

    public void Add(TourPreference preference)
    {
        _dbContext.TourPreferences.Add(preference);
    }

    public void Remove(TourPreference preference)
    {
        _dbContext.TourPreferences.Remove(preference);
    }
}
