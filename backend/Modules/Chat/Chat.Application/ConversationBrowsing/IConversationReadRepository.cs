namespace Chat.Application.ConversationBrowsing;

// Both reads cover the rooms with these keys and every direct room of the user.
public interface IConversationReadRepository
{
    // The newest message of each room. A room without messages is left out.
    Task<List<LastMessageDto>> GetLastMessagesAsync(List<string> roomKeys, Guid userId);

    // How many messages of others each room has after the user last read it.
    Task<List<UnreadRoomDto>> CountUnreadAsync(List<string> roomKeys, Guid userId);
}
