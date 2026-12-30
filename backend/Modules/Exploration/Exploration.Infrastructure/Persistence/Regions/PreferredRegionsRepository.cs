using Exploration.Application.Regions;
using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Regions;

internal sealed class PreferredRegionsRepository : IPreferredRegionsRepository
{
    // Slightly less than the real length of a degree, so that no region with the location is left out.
    private const double KilometersPerDegreeOfLatitude = 111;

    private readonly ExplorationDbContext _dbContext;

    public PreferredRegionsRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PreferredRegions?> GetByTouristIdAsync(Guid touristId)
    {
        return _dbContext.PreferredRegions.FirstOrDefaultAsync(regions => regions.TouristId == touristId);
    }

    public Task<List<PreferredRegions>> GetAllThatMayContainAsync(Location location)
    {
        var latitude = location.Latitude;

        return _dbContext.PreferredRegions
            .Where(regions => regions.Regions.Any(region =>
                Math.Abs(region.Area.Center.Latitude - latitude) * KilometersPerDegreeOfLatitude <= region.Area.RadiusKm))
            .ToListAsync();
    }

    public void Add(PreferredRegions regions)
    {
        _dbContext.PreferredRegions.Add(regions);
    }
}
