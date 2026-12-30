using Exploration.Domain.Regions;

namespace Exploration.Application.Regions;

public interface IPreferredRegionsRepository
{
    Task<PreferredRegions?> GetByTouristIdAsync(Guid touristId);
    Task<List<PreferredRegions>> GetAllAsync();
    void Add(PreferredRegions regions);
}
