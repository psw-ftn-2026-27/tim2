using Chat.Application.ChatMessages;
using Chat.Domain.ChatMessages;
using Microsoft.EntityFrameworkCore;

namespace Chat.Infrastructure.Persistence.ChatMessages;

internal sealed class ChatMessageRepository : IChatMessageRepository
{
    private readonly ChatDbContext _dbContext;

    public ChatMessageRepository(ChatDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ChatMessage?> GetByIdAsync(Guid id)
    {
        return _dbContext.ChatMessages.FirstOrDefaultAsync(message => message.Id == id);
    }

    public void Add(ChatMessage message)
    {
        _dbContext.ChatMessages.Add(message);
    }

    public void Remove(ChatMessage message)
    {
        _dbContext.ChatMessages.Remove(message);
    }
}
