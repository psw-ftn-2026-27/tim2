using System.Net;
using FluentAssertions;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationInbox;

public class NotificationInboxCommandTests : BaseIntegrationTest
{
    public NotificationInboxCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Recipient_marks_a_notification_as_read_and_it_is_stored_as_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/notifications/{NotificationSeed.ExplorersNewestUnreadGiftCard.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(notification => notification.Id == NotificationSeed.ExplorersNewestUnreadGiftCard.Id)
            .IsRead.Should().BeTrue();
    }

    [Fact]
    public async Task User_cannot_mark_someone_elses_notification_as_read_and_it_stays_unread()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/notifications/{NotificationSeed.SecondExplorersUnreadGiftCard.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(notification => notification.Id == NotificationSeed.SecondExplorersUnreadGiftCard.Id)
            .IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task Marking_a_notification_that_does_not_exist_as_read_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/notifications/{Guid.NewGuid()}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_a_notification_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/notifications/{NotificationSeed.ExplorersNewestUnreadGiftCard.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Marking_all_as_read_marks_every_unread_notification_of_the_user_and_leaves_others_unread()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/notifications/mine/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Where(notification => notification.RecipientId == WellKnownUsers.Explorer)
            .Should().OnlyContain(notification => notification.IsRead);
        assertContext.Notifications.Single(notification => notification.Id == NotificationSeed.SecondExplorersUnreadGiftCard.Id)
            .IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_all_notifications_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/notifications/mine/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Recipient_deletes_a_notification_and_it_is_no_longer_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/notifications/{NotificationSeed.ExplorersNewestUnreadGiftCard.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Any(notification => notification.Id == NotificationSeed.ExplorersNewestUnreadGiftCard.Id)
            .Should().BeFalse();
    }

    [Fact]
    public async Task Deleting_a_notification_that_does_not_exist_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/notifications/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task User_cannot_delete_someone_elses_notification_and_it_stays_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int notificationCount;
        using (var arrangeContext = Factory.CreateContext<NotificationsDbContext>())
        {
            notificationCount = arrangeContext.Notifications.Count();
        }

        var response = await client.DeleteAsync($"/api/notifications/{NotificationSeed.SecondExplorersUnreadGiftCard.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count().Should().Be(notificationCount);
        assertContext.Notifications.Any(notification => notification.Id == NotificationSeed.SecondExplorersUnreadGiftCard.Id)
            .Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_notification()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/notifications/{NotificationSeed.ExplorersNewestUnreadGiftCard.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
