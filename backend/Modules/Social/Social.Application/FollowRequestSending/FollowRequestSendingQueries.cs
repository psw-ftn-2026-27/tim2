using Identity.Contracts;
using Social.Application.FollowRequests;

namespace Social.Application.FollowRequestSending;

public sealed class FollowRequestSendingQueries
{
    private const string UnknownUser = "Unknown user";

    private readonly IFollowRequestReadRepository _followRequestReadRepository;
    private readonly IIdentityApi _identityApi;

    public FollowRequestSendingQueries(
        IFollowRequestReadRepository followRequestReadRepository,
        IIdentityApi identityApi)
    {
        _followRequestReadRepository = followRequestReadRepository;
        _identityApi = identityApi;
    }

    public async Task<FollowRelationshipDto> GetRelationshipAsync(Guid userId, Guid otherUserId)
    {
        var relationship = await _followRequestReadRepository.GetRelationshipAsync(userId, otherUserId);
        var otherUser = await _identityApi.GetExplorerAsync(otherUserId);

        return relationship with { Email = otherUser?.Email ?? UnknownUser };
    }

    public async Task<List<SentFollowRequestDto>> GetSentAsync(Guid senderId)
    {
        var requests = await _followRequestReadRepository.GetSentAsync(senderId);
        // Identity takes at most 100 IDs in one call, and these requests are not paged.
        var emails = new Dictionary<Guid, string>();
        foreach (var ids in requests.Select(request => request.ReceiverId).Distinct().Chunk(100))
        {
            foreach (var explorer in await _identityApi.GetExplorersByIdsAsync(ids))
            {
                emails[explorer.UserId] = explorer.Email;
            }
        }

        return requests
            .Select(request => request with
            {
                ReceiverEmail = emails.GetValueOrDefault(request.ReceiverId, UnknownUser)
            })
            .ToList();
    }
}
