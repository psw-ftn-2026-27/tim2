using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;
using Shared.Domain.Exceptions;

namespace Notifications.Application.NotificationInbox;

public sealed class NotificationInboxService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationInboxService(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task MarkAsReadAsync(Guid notificationId, Guid userId)
    {
        var notification = await GetNotificationAsync(notificationId);

        notification.MarkAsRead(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        var notifications = await _notificationRepository.GetUnreadByRecipientAsync(userId);

        foreach (var notification in notifications)
        {
            notification.MarkAsRead(userId);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid notificationId, Guid userId)
    {
        var notification = await GetNotificationAsync(notificationId);

        notification.EnsureOwnedBy(userId);
        _notificationRepository.Remove(notification);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Notification> GetNotificationAsync(Guid notificationId)
    {
        var notification = await _notificationRepository.GetByIdAsync(notificationId);
        if (notification is null)
        {
            throw new NotFoundException($"Notification {notificationId} does not exist.");
        }
        return notification;
    }
}
