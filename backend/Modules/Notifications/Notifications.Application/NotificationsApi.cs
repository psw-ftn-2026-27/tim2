using Notifications.Application.Notifications;
using Notifications.Contracts;
using Notifications.Domain.Notifications;
using ContractNotificationType = Notifications.Contracts.NotificationType;
using NotificationType = Notifications.Domain.Notifications.NotificationType;

namespace Notifications.Application;

public sealed class NotificationsApi : INotificationsApi
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationsApi(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task SendAsync(Guid recipientId, ContractNotificationType type, string title, string text, string? link)
    {
        var notification = new Notification(recipientId, ToDomainType(type), title, text, link, DateTime.UtcNow);

        _notificationRepository.Add(notification);
        await _unitOfWork.SaveChangesAsync();
    }

    // A value outside the contract enum reaches the domain unchanged, so the Notification constructor rejects it.
    private static NotificationType ToDomainType(ContractNotificationType type)
    {
        return type switch
        {
            ContractNotificationType.Payment => NotificationType.Payment,
            ContractNotificationType.Challenge => NotificationType.Challenge,
            _ => (NotificationType)type
        };
    }
}
