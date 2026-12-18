using System.Net;
using FluentAssertions;
using Notifications.Domain.Notifications;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSettings;

public class NotificationSettingsCommandTests : BaseIntegrationTest
{
    public NotificationSettingsCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_turns_off_a_type_and_it_is_stored_as_turned_off()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/notifications/settings/mine/WalletDeposit/turn-off", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.UserNotificationSettings.Single(settings => settings.UserId == WellKnownUsers.Explorer)
            .DisabledTypes.Should().Equal(NotificationType.WalletDeposit);
    }

    [Fact]
    public async Task Anonymous_user_cannot_turn_off_a_type()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/notifications/settings/mine/WalletDeposit/turn-off", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task User_turns_a_type_on_again_and_it_is_no_longer_stored_as_turned_off()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync("/api/notifications/settings/mine/GiftCard/turn-on", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.UserNotificationSettings.Single(settings => settings.Id == UserNotificationSettingsSeed.ThirdExplorersWithGiftCardTurnedOff.Id)
            .DisabledTypes.Should().NotContain(NotificationType.GiftCard);
    }

    [Fact]
    public async Task Anonymous_user_cannot_turn_on_a_type()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/notifications/settings/mine/GiftCard/turn-on", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
