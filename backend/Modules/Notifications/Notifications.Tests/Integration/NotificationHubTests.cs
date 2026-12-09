using System.Net;
using FluentAssertions;
using Xunit;

namespace Notifications.Tests.Integration;

public sealed class NotificationHubTests : BaseIntegrationTest
{
    public NotificationHubTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task The_notifications_connection_without_a_valid_token_is_rejected()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
