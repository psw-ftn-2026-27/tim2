using Games.Application.TreasureHuntLeaderboard;
using Shared.Domain;

namespace Games.Application.TreasureHuntAttempts;

public interface ITreasureHuntAttemptReadRepository
{
    // An attempt stored as in progress whose deadline passed before now counts as abandoned.
    Task<TreasureHuntStatisticsDto> GetStatisticsAsync(Guid treasureHuntId, DateTime now);
    // Sorted by duration, then by the earlier completion, then by ID, so the pages stay stable.
    Task<PageResult<CompletedAttemptDto>> GetCompletedAsync(Guid treasureHuntId, int page, int pageSize);
}
