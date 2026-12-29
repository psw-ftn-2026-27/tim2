using Social.Application.FollowRequests;

namespace Social.Application.PeopleDiscovery;

// Somebody the signed-in user may follow. State and PendingRequestId say whether that user follows them,
// FollowsMe whether they follow that user, and the two counts what else connects the two.
public sealed record FoundUserDto(
    Guid UserId,
    string Name,
    string Email,
    FollowRelationshipState State,
    Guid? PendingRequestId,
    bool FollowsMe,
    int FollowedByCount,
    int CommonClubCount);
