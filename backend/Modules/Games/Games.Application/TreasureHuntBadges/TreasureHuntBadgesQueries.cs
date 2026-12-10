namespace Games.Application.TreasureHuntBadges;

// A player gets at most one badge per treasure hunt, so the list stays small and is not paged.
public sealed class TreasureHuntBadgesQueries
{
    private readonly ITreasureHuntBadgeReadRepository _badgeReadRepository;

    public TreasureHuntBadgesQueries(ITreasureHuntBadgeReadRepository badgeReadRepository)
    {
        _badgeReadRepository = badgeReadRepository;
    }

    public Task<List<TreasureHuntBadgeDto>> GetByPlayerAsync(Guid playerId)
    {
        return _badgeReadRepository.GetAllByPlayerAsync(playerId);
    }
}
