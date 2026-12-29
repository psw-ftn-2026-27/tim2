namespace Social.Application.FollowRequestResponding;

public sealed record ReceivedFollowRequestDto(Guid Id, Guid SenderId, DateTime CreatedAt)
{
    // Module Identity holds the emails, so the queries class fills this in after the read.
    public string SenderEmail { get; init; } = string.Empty;
}
