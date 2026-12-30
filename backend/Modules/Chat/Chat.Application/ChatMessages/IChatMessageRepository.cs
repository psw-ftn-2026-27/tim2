using Chat.Domain.ChatMessages;

namespace Chat.Application.ChatMessages;

public interface IChatMessageRepository
{
    Task<ChatMessage?> GetByIdAsync(Guid id);
    void Add(ChatMessage message);
    void Remove(ChatMessage message);
}
