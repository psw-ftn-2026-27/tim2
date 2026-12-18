using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;

namespace Games.Domain.TreasureHuntBadges;

public sealed class TreasureHuntBadgeAwarder
{
    private const int BadgeCount = 3;

    // The order repeats the one of the leaderboard projection: the shorter duration first, then the earlier completion.
    public List<TreasureHuntBadge> Award(TreasureHunt treasureHunt, List<TreasureHuntAttempt> attempts, DateTime now)
    {
        return attempts
            .Where(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed)
            .OrderBy(attempt => attempt.CompletedAt!.Value - attempt.StartedAt)
            .ThenBy(attempt => attempt.CompletedAt)
            .Take(BadgeCount)
            .Select((attempt, index) => new TreasureHuntBadge(
                attempt.PlayerId,
                treasureHunt.Id,
                treasureHunt.Name,
                new BadgePlace(index + 1),
                now))
            .ToList();
    }
}
