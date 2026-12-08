using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntLeaderboard;

// The treasure hunt is loaded only to check that its leaderboard is available; the rows and statistics are projected.
public sealed class TreasureHuntLeaderboardQueries
{
    private readonly ITreasureHuntRepository _treasureHuntRepository;
    private readonly ITreasureHuntAttemptReadRepository _attemptReadRepository;
    private readonly IIdentityApi _identityApi;

    public TreasureHuntLeaderboardQueries(
        ITreasureHuntRepository treasureHuntRepository,
        ITreasureHuntAttemptReadRepository attemptReadRepository,
        IIdentityApi identityApi)
    {
        _treasureHuntRepository = treasureHuntRepository;
        _attemptReadRepository = attemptReadRepository;
        _identityApi = identityApi;
    }

    // A draft gets the same answer as a missing treasure hunt, so nobody can tell that the draft exists.
    public async Task<TreasureHuntLeaderboardDto> GetLeaderboardAsync(Guid treasureHuntId, Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var treasureHunt = await _treasureHuntRepository.GetByIdAsync(treasureHuntId);
        if (treasureHunt is null || !treasureHunt.IsLeaderboardAvailable())
        {
            throw new NotFoundException($"Treasure hunt {treasureHuntId} does not exist.");
        }
        var now = DateTime.UtcNow;
        var statistics = await _attemptReadRepository.GetStatisticsAsync(treasureHuntId, now);
        var completedAttempts = await _attemptReadRepository.GetCompletedAsync(treasureHuntId, page, pageSize);

        var entries = new List<LeaderboardEntryDto>();
        foreach (var attempt in completedAttempts.Items)
        {
            var place = (page - 1) * pageSize + entries.Count + 1;
            entries.Add(await ToEntryAsync(attempt, place, userId));
        }
        return new TreasureHuntLeaderboardDto(
            treasureHunt.Id,
            treasureHunt.Name,
            treasureHunt.Status == TreasureHuntStatus.Archived,
            statistics,
            new PageResult<LeaderboardEntryDto>(entries, completedAttempts.TotalCount));
    }

    // Identity offers one explorer per call, so it is called once for each row of the page.
    private async Task<LeaderboardEntryDto> ToEntryAsync(CompletedAttemptDto attempt, int place, Guid userId)
    {
        var player = await _identityApi.GetExplorerAsync(attempt.PlayerId);
        return new LeaderboardEntryDto(
            place,
            MaskEmail(player?.Email ?? string.Empty),
            attempt.DurationInSeconds,
            attempt.CompletedAt,
            attempt.PlayerId == userId);
    }

    // Keeps the first letter and the domain, for example a***@gmail.com.
    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at < 1 ? string.Empty : email[0] + "***" + email[at..];
    }
}
