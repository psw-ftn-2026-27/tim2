using Shared.Domain;

namespace Chat.Domain.ChatRooms;

// Until when one participant has read the chat; later messages of others are unread for them.
public sealed class ReadMarker : Entity
{
    public Guid UserId { get; private set; }
    public DateTime ReadAt { get; private set; }

    private ReadMarker()
    {
    }

    internal ReadMarker(Guid userId, DateTime readAt) : base(Guid.NewGuid())
    {
        UserId = userId;
        ReadAt = readAt;
    }

    internal void MoveTo(DateTime readAt)
    {
        ReadAt = readAt;
    }
}
