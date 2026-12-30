namespace Chat.Application.ChatMessages;

public sealed record ChatMessageDto(Guid Id, Guid SenderId, string Text, DateTime SentAt)
{
    // Module Identity holds the emails, so the queries class fills this in after the read.
    public string SenderEmail { get; init; } = string.Empty;
}
