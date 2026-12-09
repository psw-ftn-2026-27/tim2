using Microsoft.EntityFrameworkCore;
using Notifications.Application;
using Notifications.Domain.Notifications;
using Notifications.Domain.NotificationSettings;
using Notifications.Infrastructure.Persistence.Notifications;
using Notifications.Infrastructure.Persistence.NotificationSettings;

namespace Notifications.Infrastructure.Persistence;

internal sealed class NotificationsDbContext : DbContext, IUnitOfWork
{
    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options) { }

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserNotificationSettings> UserNotificationSettings => Set<UserNotificationSettings>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("notifications");
        builder.ConfigureNotifications();
        builder.ConfigureUserNotificationSettings();
    }
}
