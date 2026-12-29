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

    // All players of the page come from Identity in one call. A page has at most 100 rows, so it never asks for more
    // than the 100 IDs one call allows. Identity returns them in no particular order and leaves out a player who is
    // no longer an explorer, so they are matched by ID.
    private async Task<List<LeaderboardEntryDto>> ToEntriesAsync(List<CompletedAttemptDto> attempts, int firstPlace, Guid userId)
    {
        var playerIds = attempts.Select(attempt => attempt.PlayerId).Distinct().ToList();
        var explorers = await _identityApi.GetExplorersByIdsAsync(playerIds);
        var emails = explorers.ToDictionary(explorer => explorer.UserId, explorer => explorer.Email);
        return attempts
            .Select((attempt, index) => new LeaderboardEntryDto(
                firstPlace + index,
                MaskEmail(emails.GetValueOrDefault(attempt.PlayerId)),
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
