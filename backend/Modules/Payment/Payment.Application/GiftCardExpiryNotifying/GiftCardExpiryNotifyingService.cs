using System.Globalization;
using Notifications.Contracts;
using Payment.Application.GiftCards;

namespace Payment.Application.GiftCardExpiryNotifying;

// A command run by the module's periodic job, not by a user. The cards are marked before anything
// is sent, so a notification can be lost if the server stops in between, but never sent twice.
public sealed class GiftCardExpiryNotifyingService
{
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public GiftCardExpiryNotifyingService(IGiftCardRepository giftCardRepository, IUnitOfWork unitOfWork, INotificationsApi notificationsApi)
    {
        _giftCardRepository = giftCardRepository;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task NotifyAboutExpiringCardsAsync()
    {
        var now = DateTime.UtcNow;
        var giftCards = await _giftCardRepository.GetExpiringWithoutNoticeAsync(now);
        foreach (var giftCard in giftCards)
        {
            giftCard.MarkExpiryNoticeSent(now);
        }
        await _unitOfWork.SaveChangesAsync();

        foreach (var giftCard in giftCards)
        {
            await _notificationsApi.SendAsync(
                giftCard.RecipientId,
                NotificationType.GiftCard,
                "A gift card expires soon",
                $"Your gift card worth {giftCard.Amount} EC expires on {giftCard.ExpiresAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.",
                "/payment/gift-cards");
        }
    }
}
