using Social.Application.FollowRequests;

namespace Social.Application.FollowerManaging;

public sealed record FollowerDto(Guid UserId, FollowRelationshipState State, Guid FollowRequestId, Guid? PendingRequestId)
{
    // Module Identity holds the emails, so the queries class fills this in after the read.
    public string Email { get; init; } = string.Empty;
}
