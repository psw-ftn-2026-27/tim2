using Microsoft.EntityFrameworkCore;
using Social.Application.Connections;
using Social.Domain.FollowRequests;

namespace Social.Infrastructure.Persistence.Connections;

internal sealed class ConnectionReadRepository : IConnectionReadRepository
{
    private readonly SocialDbContext _dbContext;

    public ConnectionReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Dictionary<Guid, int>> CountFollowersAmongFollowedAsync(Guid userId)
    {
        var followedIds = _dbContext.FollowRequests
            .Where(request => request.SenderId == userId && request.Status == FollowRequestStatus.Accepted)
            .Select(request => request.ReceiverId);

        return _dbContext.FollowRequests
            .Where(request => request.Status == FollowRequestStatus.Accepted
                && request.ReceiverId != userId
                && followedIds.Contains(request.SenderId))
            .GroupBy(request => request.ReceiverId)
            .Select(followers => new { UserId = followers.Key, Count = followers.Count() })
            .ToDictionaryAsync(row => row.UserId, row => row.Count);
    }

    public Task<List<Guid>> GetFollowerIdsAsync(Guid userId)
    {
        return _dbContext.FollowRequests
            .Where(request => request.ReceiverId == userId && request.Status == FollowRequestStatus.Accepted)
            .Select(request => request.SenderId)
            .ToListAsync();
    }

    public async Task<Dictionary<Guid, int>> CountCommonClubsAsync(Guid userId)
    {
        var clubs = await _dbContext.Clubs
            .Where(club => club.OwnerId == userId || club.Members.Any(member => member.UserId == userId))
            .Select(club => new { club.OwnerId, MemberIds = club.Members.Select(member => member.UserId).ToList() })
            .ToListAsync();

        // The owner is a member of the club, but is not stored among its members.
        return clubs
            .SelectMany(club => club.MemberIds.Append(club.OwnerId))
            .Where(memberId => memberId != userId)
            .GroupBy(memberId => memberId)
            .ToDictionary(sharedClubs => sharedClubs.Key, sharedClubs => sharedClubs.Count());
    }
}
