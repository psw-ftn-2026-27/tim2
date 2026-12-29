namespace Social.Application.Connections;

// What connects a user to other people, read over both follow requests and clubs.
public interface IConnectionReadRepository
{
    // For each user followed by somebody the given user follows: how many of those follow them.
    Task<Dictionary<Guid, int>> CountFollowersAmongFollowedAsync(Guid userId);

    // For each user who is in a club with the given user: how many clubs they are both in.
    Task<Dictionary<Guid, int>> CountCommonClubsAsync(Guid userId);

    Task<List<Guid>> GetFollowerIdsAsync(Guid userId);
}
