using Chat.Domain.ChatMessages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chat.Infrastructure.Persistence.ChatMessages;

internal static class ChatMessageConfiguration
{
    public static void ConfigureChatMessages(this ModelBuilder modelBuilder)
    {
        ConfigureChatMessage(modelBuilder.Entity<ChatMessage>());
    }

    private static void ConfigureChatMessage(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.Property(message => message.Text).HasMaxLength(ChatMessage.MaxTextLength);
        builder.HasIndex(message => new { message.RoomId, message.SentAt });
    }
}
