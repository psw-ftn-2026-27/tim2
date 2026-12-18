namespace Notifications.Contracts;

public interface INotificationsApi
{
    Task SendAsync(Guid recipientId, NotificationType type, string title, string text, string? link);
}
