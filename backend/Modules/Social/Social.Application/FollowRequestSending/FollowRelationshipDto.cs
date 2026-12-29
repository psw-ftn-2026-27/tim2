using Social.Application.FollowRequests;

namespace Social.Application.FollowRequestSending;

public sealed record FollowRelationshipDto(FollowRelationshipState State, Guid? PendingRequestId)
{
    // The other user's email. Module Identity holds it, so the queries class fills it in after the read.
    public string Email { get; init; } = string.Empty;
}
