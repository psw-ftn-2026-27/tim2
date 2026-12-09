using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.NotificationSettings;
using Notifications.Domain.Notifications;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSettings;

public class NotificationSettingsQueryTests : BaseIntegrationTest
{
    public NotificationSettingsQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Settings_list_every_platform_type_with_the_users_turned_off_types()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var settings = await client.GetFromJsonAsync<List<NotificationTypeSettingDto>>("/api/notifications/settings/mine", JsonOptions);

        var seeded = UserNotificationSettingsSeed.ThirdExplorersWithGiftCardTurnedOff;
        settings.Should().BeEquivalentTo(Enum.GetValues<NotificationType>()
            .Select(type => new NotificationTypeSettingDto(type, !seeded.DisabledTypes.Contains(type))));
    }

    [Fact]
    public async Task Another_users_turned_off_types_do_not_turn_off_the_users_types()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var settings = await client.GetFromJsonAsync<List<NotificationTypeSettingDto>>("/api/notifications/settings/mine", JsonOptions);

        settings.Should().BeEquivalentTo(Enum.GetValues<NotificationType>()
            .Select(type => new NotificationTypeSettingDto(type, true)));
    }
}
