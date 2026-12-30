using Chat.Application;
using Chat.Domain.ChatMessages;
using Chat.Domain.ChatRooms;
using Chat.Infrastructure.Persistence.ChatMessages;
using Chat.Infrastructure.Persistence.ChatRooms;
using Microsoft.EntityFrameworkCore;

namespace Chat.Infrastructure.Persistence;

internal sealed class ChatDbContext : DbContext, IUnitOfWork
{
    public ChatDbContext(DbContextOptions<ChatDbContext> options) : base(options) { }

    public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("chat");
        builder.ConfigureChatRooms();
        builder.ConfigureChatMessages();
    }
}
