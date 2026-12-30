using Exploration.Application.PreferredRegionManagement;
using Exploration.Application.Regions;
using Exploration.Domain.Regions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Regions;

internal sealed class PreferredRegionsReadRepository : IPreferredRegionsReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public PreferredRegionsReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<PreferredRegionDto>> GetByTouristIdAsync(Guid touristId)
    {
        return ProjectToDtos(RegionsOf(touristId).OrderBy(region => region.Name)).ToListAsync();
    }

    public Task<PreferredRegionDto?> GetRegionAsync(Guid touristId, Guid regionId)
    {
        return ProjectToDtos(RegionsOf(touristId).Where(region => region.Id == regionId)).FirstOrDefaultAsync();
    }

    private IQueryable<PreferredRegion> RegionsOf(Guid touristId)
    {
        return _dbContext.PreferredRegions
            .Where(regions => regions.TouristId == touristId)
            .SelectMany(regions => regions.Regions);
    }

    private static IQueryable<PreferredRegionDto> ProjectToDtos(IQueryable<PreferredRegion> regions)
    {
        return regions.Select(region => new PreferredRegionDto(
            region.Id,
            region.Name,
            region.Area.Center.Latitude,
            region.Area.Center.Longitude,
            region.Area.RadiusKm));
    }
}
