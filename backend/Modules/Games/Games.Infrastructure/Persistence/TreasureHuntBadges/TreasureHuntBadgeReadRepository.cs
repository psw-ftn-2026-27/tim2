using Games.Application.TreasureHuntBadges;
using Games.Domain.TreasureHuntBadges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TreasureHuntBadges;

internal sealed class TreasureHuntBadgeReadRepository : ITreasureHuntBadgeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public TreasureHuntBadgeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Whether the treasure hunt still exists is read in the same query; the image key is derived from the place in memory.
    public async Task<List<TreasureHuntBadgeDto>> GetAllByPlayerAsync(Guid playerId)
    {
        var rows = await _dbContext.TreasureHuntBadges
            .AsNoTracking()
            .Where(badge => badge.PlayerId == playerId)
            .OrderByDescending(badge => badge.AwardedAt)
            .ThenBy(badge => badge.Id)
            .Select(badge => new BadgeRow
            {
                Name = badge.Name,
                Place = badge.Place.Value,
                TreasureHuntName = badge.TreasureHuntName,
                AwardedAt = badge.AwardedAt,
                TreasureHuntId = badge.TreasureHuntId,
                TreasureHuntExists = _dbContext.TreasureHunts.Any(treasureHunt => treasureHunt.Id == badge.TreasureHuntId)
            })
            .ToListAsync();

        return rows.Select(ToDto).ToList();
    }

    private static TreasureHuntBadgeDto ToDto(BadgeRow row)
    {
        return new TreasureHuntBadgeDto(
            row.Name,
            new BadgePlace(row.Place).ImageKey(),
            row.Place,
            row.TreasureHuntName,
            row.AwardedAt,
            row.TreasureHuntId,
            row.TreasureHuntExists);
    }

    private sealed class BadgeRow
    {
        public string Name { get; init; } = null!;
        public int Place { get; init; }
        public string TreasureHuntName { get; init; } = null!;
        public DateTime AwardedAt { get; init; }
        public Guid TreasureHuntId { get; init; }
        public bool TreasureHuntExists { get; init; }
    }
}
