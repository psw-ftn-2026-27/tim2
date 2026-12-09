using Notifications.Application.NotificationInbox;
using Notifications.Application.Notifications;
using Shared.Tests;

namespace Notifications.Tests.Integration;

// Live delivery goes out of the process to a browser and has no test instance, so tests record what was handed to it.
public sealed class FakeNotificationDelivery : INotificationDelivery
{
    // Delivery to this recipient always fails, so a test can check that a failed delivery does not fail the sender's action.
    public static readonly Guid FailingRecipient = WellKnownUsers.Explorer;

    private readonly List<(Guid RecipientId, NotificationDto Notification)> _deliveries = [];

    public IReadOnlyList<(Guid RecipientId, NotificationDto Notification)> Deliveries => _deliveries;

    public Task DeliverAsync(Guid recipientId, NotificationDto notification)
    {
        if (recipientId == FailingRecipient)
        {
            throw new InvalidOperationException("Delivery failed.");
        }

        _deliveries.Add((recipientId, notification));
        return Task.CompletedTask;
    }
}
