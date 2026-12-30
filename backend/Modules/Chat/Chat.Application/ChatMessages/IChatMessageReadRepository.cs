using Shared.Domain;

namespace Chat.Application.ChatMessages;

public interface IChatMessageReadRepository
{
    // Page 1 holds the newest messages.
    Task<PageResult<ChatMessageDto>> GetByRoomAsync(Guid roomId, int page, int pageSize);

    // Messages of others sent after readAt, or all of them while the user has never read the chat.
    Task<int> CountUnreadAsync(Guid roomId, Guid userId, DateTime? readAt);
}
