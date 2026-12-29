using Identity.Contracts;
using Social.Application.FollowRequests;

namespace Social.Application.FollowRequestResponding;

public sealed class FollowRequestRespondingQueries
{
    private const string UnknownUser = "Unknown user";

    private readonly IFollowRequestReadRepository _followRequestReadRepository;
    private readonly IIdentityApi _identityApi;

    public FollowRequestRespondingQueries(
        IFollowRequestReadRepository followRequestReadRepository,
        IIdentityApi identityApi)
    {
        _followRequestReadRepository = followRequestReadRepository;
        _identityApi = identityApi;
    }

    public async Task<List<ReceivedFollowRequestDto>> GetReceivedAsync(Guid receiverId)
    {
        var requests = await _followRequestReadRepository.GetReceivedAsync(receiverId);
        // Identity takes at most 100 IDs in one call, and these requests are not paged.
        var emails = new Dictionary<Guid, string>();
        foreach (var ids in requests.Select(request => request.SenderId).Distinct().Chunk(100))
        {
            foreach (var explorer in await _identityApi.GetExplorersByIdsAsync(ids))
            {
                emails[explorer.UserId] = explorer.Email;
            }
        }

        return requests
            .Select(request => request with
            {
                SenderEmail = emails.GetValueOrDefault(request.SenderId, UnknownUser)
            })
            .ToList();
    }
}
