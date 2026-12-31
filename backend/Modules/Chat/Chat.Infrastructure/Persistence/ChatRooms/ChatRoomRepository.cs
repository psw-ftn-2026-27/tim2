using Chat.Application.ChatRooms;
using Chat.Domain.ChatRooms;
using Microsoft.EntityFrameworkCore;

namespace Chat.Infrastructure.Persistence.ChatRooms;

internal sealed class ChatRoomRepository : IChatRoomRepository
{
    private readonly ChatDbContext _dbContext;

    public ChatRoomRepository(ChatDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ChatRoom?> GetByKeyAsync(string key)
    {
        return _dbContext.ChatRooms.FirstOrDefaultAsync(room => room.Key == key);
    }

    public void Add(ChatRoom room)
    {
        _dbContext.ChatRooms.Add(room);
    }
}
