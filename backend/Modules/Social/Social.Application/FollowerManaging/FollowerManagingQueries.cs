using Identity.Contracts;
using Shared.Domain;
using Social.Application.FollowRequests;

namespace Social.Application.FollowerManaging;

public sealed class FollowerManagingQueries
{
    private const string UnknownUser = "Unknown user";

    private readonly IFollowRequestReadRepository _followRequestReadRepository;
    private readonly IIdentityApi _identityApi;

    public FollowerManagingQueries(
        IFollowRequestReadRepository followRequestReadRepository,
        IIdentityApi identityApi)
    {
        _followRequestReadRepository = followRequestReadRepository;
        _identityApi = identityApi;
    }

    public async Task<PageResult<FollowerDto>> GetFollowersAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var followers = await _followRequestReadRepository.GetFollowersAsync(userId, page, pageSize);
        var emails = await GetEmailsAsync(followers.Items.Select(follower => follower.UserId));
        var items = followers.Items
            .Select(follower => follower with { Email = emails.GetValueOrDefault(follower.UserId, UnknownUser) })
            .ToList();

        return new PageResult<FollowerDto>(items, followers.TotalCount);
    }

    public async Task<PageResult<FollowedUserDto>> GetFollowingAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var following = await _followRequestReadRepository.GetFollowingAsync(userId, page, pageSize);
        var emails = await GetEmailsAsync(following.Items.Select(followed => followed.UserId));
        var items = following.Items
            .Select(followed => followed with { Email = emails.GetValueOrDefault(followed.UserId, UnknownUser) })
            .ToList();

        return new PageResult<FollowedUserDto>(items, following.TotalCount);
    }

    private async Task<Dictionary<Guid, string>> GetEmailsAsync(IEnumerable<Guid> userIds)
    {
        var explorers = await _identityApi.GetExplorersByIdsAsync(userIds.ToList());

        return explorers.ToDictionary(explorer => explorer.UserId, explorer => explorer.Email);
    }
}
