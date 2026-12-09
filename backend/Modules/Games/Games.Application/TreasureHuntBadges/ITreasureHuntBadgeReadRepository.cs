namespace Games.Application.TreasureHuntBadges;

public interface ITreasureHuntBadgeReadRepository
{
    // The newest badge first.
    Task<List<TreasureHuntBadgeDto>> GetAllByPlayerAsync(Guid playerId);
}
