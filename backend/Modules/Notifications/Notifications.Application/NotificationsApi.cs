using AutoMapper;
using Microsoft.Extensions.Logging;
using Notifications.Application.NotificationInbox;
using Notifications.Application.Notifications;
using Notifications.Application.NotificationSettings;
using Notifications.Contracts;
using Notifications.Domain.Notifications;
using ContractNotificationType = Notifications.Contracts.NotificationType;
using NotificationType = Notifications.Domain.Notifications.NotificationType;

namespace Notifications.Application;

public sealed class NotificationsApi : INotificationsApi
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserNotificationSettingsRepository _settingsRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationDelivery _notificationDelivery;
    private readonly IMapper _mapper;
    private readonly ILogger<NotificationsApi> _logger;

    public NotificationsApi(
        INotificationRepository notificationRepository,
        IUserNotificationSettingsRepository settingsRepository,
        IUnitOfWork unitOfWork,
        INotificationDelivery notificationDelivery,
        IMapper mapper,
        ILogger<NotificationsApi> logger)
    {
        _notificationRepository = notificationRepository;
        _settingsRepository = settingsRepository;
        _unitOfWork = unitOfWork;
        _notificationDelivery = notificationDelivery;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task SendAsync(Guid recipientId, ContractNotificationType type, string title, string text, string? link)
    {
        // A failed notification must never fail the sender's action, so the error is logged and not rethrown.
        try
        {
            var domainType = ToDomainType(type);

            // A recipient without settings receives every type; the sending module never knows about settings.
            var settings = await _settingsRepository.GetByUserIdAsync(recipientId);
            if (settings is not null && !settings.IsTurnedOn(domainType))
            {
                return;
            }

            var notification = new Notification(recipientId, domainType, title, text, link, DateTime.UtcNow);

            _notificationRepository.Add(notification);
            await _unitOfWork.SaveChangesAsync();

            await _notificationDelivery.DeliverAsync(recipientId, _mapper.Map<NotificationDto>(notification));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Sending a notification to user {RecipientId} failed.", recipientId);
        }
    }

    // A value outside the contract enum reaches the domain unchanged, so the Notification constructor rejects it.
    private static NotificationType ToDomainType(ContractNotificationType type)
    {
        return type switch
        {
            ContractNotificationType.GiftCard => NotificationType.GiftCard,
            ContractNotificationType.WalletDeposit => NotificationType.WalletDeposit,
            ContractNotificationType.TourPurchase => NotificationType.TourPurchase,
            ContractNotificationType.Challenge => NotificationType.Challenge,
            ContractNotificationType.PriceDrop => NotificationType.PriceDrop,
            ContractNotificationType.TourPublished => NotificationType.TourPublished,
            ContractNotificationType.TourReview => NotificationType.TourReview,
            ContractNotificationType.SurveyRecommendation => NotificationType.SurveyRecommendation,
            ContractNotificationType.Budget => NotificationType.Budget,
            _ => (NotificationType)type
        };
    }
}
