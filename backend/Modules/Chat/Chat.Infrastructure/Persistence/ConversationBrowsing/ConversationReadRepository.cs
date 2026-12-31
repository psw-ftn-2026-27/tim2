using Chat.Application.ConversationBrowsing;
using Chat.Domain.ChatRooms;
using Microsoft.EntityFrameworkCore;

namespace Chat.Infrastructure.Persistence.ConversationBrowsing;

internal sealed class ConversationReadRepository : IConversationReadRepository
{
    private readonly ChatDbContext _dbContext;

    public ConversationReadRepository(ChatDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<LastMessageDto>> GetLastMessagesAsync(List<string> roomKeys, Guid userId)
    {
        return Rooms(roomKeys, userId)
            .SelectMany(room => _dbContext.ChatMessages
                .Where(message => message.RoomId == room.Id)
                .OrderByDescending(message => message.SentAt)
                .Take(1)
                .Select(message => new LastMessageDto(room.Key, message.Text, message.SentAt)))
            .ToListAsync();
    }

    public Task<List<UnreadRoomDto>> CountUnreadAsync(List<string> roomKeys, Guid userId)
    {
        return Rooms(roomKeys, userId)
            .Select(room => new UnreadRoomDto(
                room.Key,
                _dbContext.ChatMessages.Count(message => message.RoomId == room.Id
                    && message.SenderId != userId
                    && !room.ReadMarkers.Any(marker => marker.UserId == userId && marker.ReadAt >= message.SentAt))))
            .ToListAsync();
    }

    private IQueryable<ChatRoom> Rooms(List<string> roomKeys, Guid userId)
    {
        var userIdInKey = userId.ToString();

        return _dbContext.ChatRooms.Where(room =>
            roomKeys.Contains(room.Key)
            || (room.Key.StartsWith(ChatRoom.DirectKeyPrefix) && room.Key.Contains(userIdInKey)));
    }
}
