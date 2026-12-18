using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TreasureHunts;

internal sealed class TreasureHuntRepository : ITreasureHuntRepository
{
    private readonly GamesDbContext _dbContext;

    public TreasureHuntRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TreasureHunt?> GetByIdAsync(Guid id)
    {
        return _dbContext.TreasureHunts.FirstOrDefaultAsync(treasureHunt => treasureHunt.Id == id);
    }

    public void Add(TreasureHunt treasureHunt)
    {
        _dbContext.TreasureHunts.Add(treasureHunt);
    }

    public void Remove(TreasureHunt treasureHunt)
    {
        _dbContext.TreasureHunts.Remove(treasureHunt);
    }
}
