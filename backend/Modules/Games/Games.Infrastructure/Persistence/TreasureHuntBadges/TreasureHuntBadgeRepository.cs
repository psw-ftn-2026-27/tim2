using Games.Application.TreasureHuntBadges;
using Games.Domain.TreasureHuntBadges;

namespace Games.Infrastructure.Persistence.TreasureHuntBadges;

internal sealed class TreasureHuntBadgeRepository : ITreasureHuntBadgeRepository
{
    private readonly GamesDbContext _dbContext;

    public TreasureHuntBadgeRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void AddRange(List<TreasureHuntBadge> badges)
    {
        _dbContext.TreasureHuntBadges.AddRange(badges);
    }
}
