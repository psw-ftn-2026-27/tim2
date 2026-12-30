using Chat.Application;
using Chat.Application.ChatMessages;
using Chat.Application.ChatRooms;
using Chat.Application.ConversationBrowsing;
using Chat.Application.Messaging;
using Chat.Application.Moderation;
using Chat.Infrastructure.Persistence;
using Chat.Infrastructure.Persistence.ChatMessages;
using Chat.Infrastructure.Persistence.ChatRooms;
using Chat.Infrastructure.Persistence.ConversationBrowsing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Chat.Infrastructure;

public static class ChatModuleExtensions
{
    public static IServiceCollection AddChatModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<ChatDbContext>(configuration, "chat");
        services.AddHostedService<ChatModuleInitializer>();

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ChatDbContext>());
        services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();
        services.AddScoped<IChatMessageReadRepository, ChatMessageReadRepository>();
        services.AddScoped<IConversationReadRepository, ConversationReadRepository>();

        services.AddScoped<ChatSubjects>();
        services.AddScoped<MessagingService>();
        services.AddScoped<MessagingQueries>();
        services.AddScoped<ConversationBrowsingQueries>();
        services.AddScoped<ModerationService>();

        return services;
    }
}
