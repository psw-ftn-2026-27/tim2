using Chat.Domain.ChatRooms;

namespace Chat.Application.ChatRooms;

public interface IChatRoomRepository
{
    Task<ChatRoom?> GetByKeyAsync(string key);
    void Add(ChatRoom room);
}
