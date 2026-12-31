namespace Chat.Application.ChatRooms;

// Tells the open pages of the participants that a chat changed; the pages then read it again.
public interface IChatDelivery
{
    Task ChatChangedAsync(IReadOnlyList<Guid> userIds, ChatChangedDto chat);
}
