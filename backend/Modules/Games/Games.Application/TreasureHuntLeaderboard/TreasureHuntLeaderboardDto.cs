using Shared.Domain;

namespace Games.Application.TreasureHuntLeaderboard;

// IsLocked marks an archived treasure hunt, whose leaderboard no longer changes.
public sealed record TreasureHuntLeaderboardDto(
    Guid Id,
    string Name,
    bool IsLocked,
    TreasureHuntStatisticsDto Statistics,
    PageResult<LeaderboardEntryDto> Entries);
