using Social.Domain.FollowRequests;

namespace Social.Application.FollowRequestSending;

public sealed record SentFollowRequestDto(Guid Id, Guid ReceiverId, FollowRequestStatus Status, DateTime CreatedAt)
{
    // Module Identity holds the emails, so the queries class fills this in after the read.
    public string ReceiverEmail { get; init; } = string.Empty;
}
