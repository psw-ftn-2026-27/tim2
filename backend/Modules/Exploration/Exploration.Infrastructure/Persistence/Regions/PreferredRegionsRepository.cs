using Exploration.Application.Regions;
using Exploration.Domain.Regions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Regions;

internal sealed class PreferredRegionsRepository : IPreferredRegionsRepository
{
    private readonly ExplorationDbContext _dbContext;

    public PreferredRegionsRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PreferredRegions?> GetByTouristIdAsync(Guid touristId)
    {
        return _dbContext.PreferredRegions.FirstOrDefaultAsync(regions => regions.TouristId == touristId);
    }

    public Task<List<PreferredRegions>> GetAllAsync()
    {
        return _dbContext.PreferredRegions.ToListAsync();
    }

    public void Add(PreferredRegions regions)
    {
        _dbContext.PreferredRegions.Add(regions);
    }
}
