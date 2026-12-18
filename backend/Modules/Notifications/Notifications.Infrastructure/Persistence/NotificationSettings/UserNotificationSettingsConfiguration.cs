using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.NotificationSettings;

namespace Notifications.Infrastructure.Persistence.NotificationSettings;

internal static class UserNotificationSettingsConfiguration
{
    public static void ConfigureUserNotificationSettings(this ModelBuilder modelBuilder)
    {
        ConfigureUserNotificationSettings(modelBuilder.Entity<UserNotificationSettings>());
    }

    private static void ConfigureUserNotificationSettings(EntityTypeBuilder<UserNotificationSettings> builder)
    {
        builder.HasIndex(settings => settings.UserId).IsUnique();
        builder.PrimitiveCollection(settings => settings.DisabledTypes).ElementType().HasConversion<string>();
    }
}
