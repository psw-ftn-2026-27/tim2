using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Chat.Domain.ChatMessages;

public sealed class ChatMessage : AggregateRoot
{
    public const int MaxTextLength = 1000;

    public Guid RoomId { get; private set; }
    public Guid SenderId { get; private set; }
    public string Text { get; private set; }
    public DateTime SentAt { get; private set; }

    private ChatMessage()
    {
        Text = null!;
    }

    // Internal, so that a message is written only through its room, which checks who may write.
    internal ChatMessage(Guid roomId, Guid senderId, string text, DateTime sentAt)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("A message cannot be empty.");
        }
        if (text.Trim().Length > MaxTextLength)
        {
            throw new DomainException($"A message can have at most {MaxTextLength} characters.");
        }

        RoomId = roomId;
        SenderId = senderId;
        Text = text.Trim();
        SentAt = sentAt;
    }
}
