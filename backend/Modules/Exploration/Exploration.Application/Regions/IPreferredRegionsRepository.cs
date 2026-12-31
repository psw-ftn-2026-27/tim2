using Exploration.Domain.Regions;

namespace Exploration.Application.Regions;

public interface IPreferredRegionsRepository
{
    Task<PreferredRegions?> GetByTouristIdAsync(Guid touristId);
    void Add(PreferredRegions regions);
}
