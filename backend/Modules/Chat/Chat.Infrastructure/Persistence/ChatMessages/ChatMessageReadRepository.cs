using Chat.Application.ChatMessages;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Chat.Infrastructure.Persistence.ChatMessages;

internal sealed class ChatMessageReadRepository : IChatMessageReadRepository
{
    private readonly ChatDbContext _dbContext;

    public ChatMessageReadRepository(ChatDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<ChatMessageDto>> GetByRoomAsync(Guid roomId, int page, int pageSize)
    {
        var messages = _dbContext.ChatMessages.Where(message => message.RoomId == roomId);

        var totalCount = await messages.CountAsync();
        var items = await messages
            .OrderByDescending(message => message.SentAt)
            .ThenBy(message => message.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(message => new ChatMessageDto(message.Id, message.SenderId, message.Text, message.SentAt))
            .ToListAsync();

        return new PageResult<ChatMessageDto>(items, totalCount);
    }

    public Task<int> CountUnreadAsync(Guid roomId, Guid userId, DateTime? readAt)
    {
        return _dbContext.ChatMessages.CountAsync(message => message.RoomId == roomId
            && message.SenderId != userId
            && (readAt == null || message.SentAt > readAt));
    }
}
