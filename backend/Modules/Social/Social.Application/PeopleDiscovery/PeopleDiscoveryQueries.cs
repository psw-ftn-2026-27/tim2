using Identity.Contracts;
using Shared.Domain;
using Social.Application.Connections;
using Social.Application.FollowRequests;

namespace Social.Application.PeopleDiscovery;

public sealed class PeopleDiscoveryQueries
{
    private const int SuggestionCount = 3;

    private readonly IConnectionReadRepository _connectionReadRepository;
    private readonly IFollowRequestReadRepository _followRequestReadRepository;
    private readonly IIdentityApi _identityApi;

    public PeopleDiscoveryQueries(
        IConnectionReadRepository connectionReadRepository,
        IFollowRequestReadRepository followRequestReadRepository,
        IIdentityApi identityApi)
    {
        _connectionReadRepository = connectionReadRepository;
        _followRequestReadRepository = followRequestReadRepository;
        _identityApi = identityApi;
    }

    public async Task<PageResult<FoundUserDto>> SearchAsync(Guid userId, string? name, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Every name contains the empty text, so an empty search would list everybody.
        if (string.IsNullOrWhiteSpace(name))
        {
            return new PageResult<FoundUserDto>([], 0);
        }

        // Identity searches whole emails, so the matches outside the name are dropped here.
        var searchedName = name.Trim();
        var explorers = await _identityApi.SearchExplorersByEmailAsync(searchedName);
        var matches = explorers
            .Where(explorer => explorer.UserId != userId
                && NameOf(explorer.Email).Contains(searchedName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // All matches are ranked before the page is cut out of them.
        var users = await ToRankedUsersAsync(
            userId,
            matches,
            await _connectionReadRepository.CountFollowersAmongFollowedAsync(userId),
            await _connectionReadRepository.CountCommonClubsAsync(userId));

        return new PageResult<FoundUserDto>(users.Skip((page - 1) * pageSize).Take(pageSize).ToList(), users.Count);
    }

    // Only people who are connected to the user in some way, and whom they could start following.
    public async Task<List<FoundUserDto>> GetSuggestionsAsync(Guid userId)
    {
        var followedByCounts = await _connectionReadRepository.CountFollowersAmongFollowedAsync(userId);
        var commonClubCounts = await _connectionReadRepository.CountCommonClubsAsync(userId);

        var connected = await GetExplorersAsync(followedByCounts.Keys.Union(commonClubCounts.Keys).ToList());
        var users = await ToRankedUsersAsync(userId, connected, followedByCounts, commonClubCounts);

        return users
            .Where(user => user.State == FollowRelationshipState.Follow)
            .Take(SuggestionCount)
            .ToList();
    }

    // Identity takes at most 100 IDs in one call.
    private async Task<List<ExplorerSummary>> GetExplorersAsync(List<Guid> userIds)
    {
        var explorers = new List<ExplorerSummary>();
        foreach (var ids in userIds.Chunk(100))
        {
            explorers.AddRange(await _identityApi.GetExplorersByIdsAsync(ids));
        }

        return explorers;
    }

    // Those followed by more of the people the user follows come first, then those in more of the user's clubs.
    private async Task<List<FoundUserDto>> ToRankedUsersAsync(
        Guid userId,
        List<ExplorerSummary> explorers,
        Dictionary<Guid, int> followedByCounts,
        Dictionary<Guid, int> commonClubCounts)
    {
        var relationships = await _followRequestReadRepository.GetRelationshipsAsync(
            userId, explorers.Select(explorer => explorer.UserId).ToList());
        var followerIds = (await _connectionReadRepository.GetFollowerIdsAsync(userId)).ToHashSet();

        return explorers
            .Select(explorer => new FoundUserDto(
                explorer.UserId,
                NameOf(explorer.Email),
                explorer.Email,
                relationships[explorer.UserId].State,
                relationships[explorer.UserId].PendingRequestId,
                followerIds.Contains(explorer.UserId),
                followedByCounts.GetValueOrDefault(explorer.UserId),
                commonClubCounts.GetValueOrDefault(explorer.UserId)))
            .OrderByDescending(user => user.FollowedByCount)
            .ThenByDescending(user => user.CommonClubCount)
            .ThenBy(user => user.Name)
            .ThenBy(user => user.Email)
            .ToList();
    }

    // Accounts have no name yet, so the part of the email before the @ stands for it.
    private static string NameOf(string email)
    {
        return email.Split('@')[0];
    }
}
