using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.NotificationInbox;
using Notifications.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationInbox;

public class NotificationInboxQueryTests : BaseIntegrationTest
{
    public NotificationInboxQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task List_holds_only_the_users_notifications_newest_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var notifications = await client.GetFromJsonAsync<PageResult<NotificationDto>>("/api/notifications/mine", JsonOptions);

        var expectedIds = NotificationSeed.All
            .Where(notification => notification.RecipientId == WellKnownUsers.Explorer)
            .OrderByDescending(notification => notification.CreatedAt)
            .Select(notification => notification.Id);
        notifications!.Items.Select(notification => notification.Id).Should().Equal(expectedIds);
        notifications.TotalCount.Should().Be(expectedIds.Count());
    }

    [Fact]
    public async Task Unread_count_counts_only_the_users_unread_notifications()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var unread = await client.GetFromJsonAsync<UnreadNotificationCountDto>("/api/notifications/mine/unread-count", JsonOptions);

        unread!.Count.Should().Be(NotificationSeed.All.Count(notification =>
            notification.RecipientId == WellKnownUsers.Explorer && !notification.IsRead));
    }
}
