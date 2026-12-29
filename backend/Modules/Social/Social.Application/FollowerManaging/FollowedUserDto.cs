namespace Social.Application.FollowerManaging;

public sealed record FollowedUserDto(Guid UserId, Guid FollowRequestId)
{
    // Module Identity holds the emails, so the queries class fills this in after the read.
    public string Email { get; init; } = string.Empty;
}
