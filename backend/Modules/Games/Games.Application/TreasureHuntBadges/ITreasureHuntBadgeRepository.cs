using Games.Domain.TreasureHuntBadges;

namespace Games.Application.TreasureHuntBadges;

public interface ITreasureHuntBadgeRepository
{
    void AddRange(List<TreasureHuntBadge> badges);
}
