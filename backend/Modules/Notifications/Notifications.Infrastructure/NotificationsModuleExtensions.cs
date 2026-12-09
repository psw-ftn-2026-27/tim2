using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application;
using Notifications.Application.NotificationInbox;
using Notifications.Application.Notifications;
using Notifications.Application.NotificationSettings;
using Notifications.Contracts;
using Notifications.Infrastructure.Persistence;
using Notifications.Infrastructure.Persistence.Notifications;
using Notifications.Infrastructure.Persistence.NotificationSettings;
using Shared.Infrastructure;

namespace Notifications.Infrastructure;

public static class NotificationsModuleExtensions
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<NotificationsDbContext>(configuration, "notifications");
        services.AddHostedService<NotificationsModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<NotificationsMapperProfile>());

        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<NotificationsDbContext>());
        services.AddScoped<INotificationReadRepository, NotificationReadRepository>();
        services.AddScoped<IUserNotificationSettingsRepository, UserNotificationSettingsRepository>();

        services.AddScoped<NotificationInboxService>();
        services.AddScoped<NotificationInboxQueries>();
        services.AddScoped<NotificationSettingsService>();
        services.AddScoped<NotificationSettingsQueries>();
        services.AddScoped<INotificationsApi, NotificationsApi>();

        return services;
    }
}
