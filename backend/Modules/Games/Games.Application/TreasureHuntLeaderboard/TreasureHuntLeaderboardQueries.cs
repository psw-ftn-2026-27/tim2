using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntLeaderboard;

// The treasure hunt is loaded because the rule that a draft has no leaderboard lives in the aggregate
// (IsLeaderboardAvailable), as a derived value like in TreasureHuntSolvingQueries. Reading only its status through
// the read repository would repeat that rule here. The rows and the statistics are projected.
public sealed class TreasureHuntLeaderboardQueries
{
    private const string UnknownPlayer = "Unknown player";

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
        var statistics = await _attemptReadRepository.GetStatisticsAsync(treasureHuntId, DateTime.UtcNow);
        var completedAttempts = await _attemptReadRepository.GetCompletedAsync(treasureHuntId, page, pageSize);
        var entries = await ToEntriesAsync(completedAttempts.Items, (page - 1) * pageSize + 1, userId);

        return new TreasureHuntLeaderboardDto(
            treasureHunt.Id,
            treasureHunt.Name,
            treasureHunt.Status == TreasureHuntStatus.Archived,
            statistics,
            new PageResult<LeaderboardEntryDto>(entries, completedAttempts.TotalCount));
    }

    // Identity offers one explorer per call, so each distinct player of the page costs one call (at most one per row).
    // A call returning several explorers by their IDs would be a new member of Identity.Contracts, which is a request
    // to the platform team.
    private async Task<List<LeaderboardEntryDto>> ToEntriesAsync(List<CompletedAttemptDto> attempts, int firstPlace, Guid userId)
    {
        var players = new Dictionary<Guid, string>();
        foreach (var playerId in attempts.Select(attempt => attempt.PlayerId).Distinct())
        {
            var player = await _identityApi.GetExplorerAsync(playerId);
            players[playerId] = MaskEmail(player?.Email);
        }
        return attempts
            .Select((attempt, index) => new LeaderboardEntryDto(
                firstPlace + index,
                players[attempt.PlayerId],
                attempt.DurationInSeconds,
                attempt.CompletedAt,
                attempt.PlayerId == userId))
            .ToList();
    }

    // Keeps the first letter and the domain, for example a***@gmail.com, so a full email never leaves the server.
    private static string MaskEmail(string? email)
    {
        var at = email?.IndexOf('@') ?? -1;
        return at < 1 ? UnknownPlayer : email![0] + "***" + email[at..];
    }
}
