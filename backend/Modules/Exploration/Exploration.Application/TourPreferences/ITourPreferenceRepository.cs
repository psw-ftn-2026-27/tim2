using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourPreferences;

public interface ITourPreferenceRepository
{
    Task<TourPreference?> GetByTouristIdAsync(Guid touristId);
    Task<List<TourPreference>> GetAllByDifficultyAsync(TourDifficulty difficulty);
    void Add(TourPreference preference);
    void Remove(TourPreference preference);
}
