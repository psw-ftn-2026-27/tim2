using Exploration.Application.PreferredRegionManagement;

namespace Exploration.Application.Regions;

public interface IPreferredRegionsReadRepository
{
    Task<List<PreferredRegionDto>> GetByTouristIdAsync(Guid touristId);
    Task<PreferredRegionDto?> GetRegionAsync(Guid touristId, Guid regionId);
}
