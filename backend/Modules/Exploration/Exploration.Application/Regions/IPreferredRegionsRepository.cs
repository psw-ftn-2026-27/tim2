using Exploration.Domain.Locations;
using Exploration.Domain.Regions;

namespace Exploration.Application.Regions;

public interface IPreferredRegionsRepository
{
    Task<PreferredRegions?> GetByTouristIdAsync(Guid touristId);

    // Leaves out tourists whose regions are all too far north or south of the location. RegionArea.Contains decides
    // about the rest.
    Task<List<PreferredRegions>> GetAllThatMayContainAsync(Location location);
    void Add(PreferredRegions regions);
}
