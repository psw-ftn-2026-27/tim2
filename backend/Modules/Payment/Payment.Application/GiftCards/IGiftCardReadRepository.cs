using Payment.Application.Shopping;

namespace Payment.Application.GiftCards;

public interface IGiftCardReadRepository
{
    Task<List<UsableGiftCardDto>> GetUsableByRecipientAsync(Guid recipientId, DateTime now);
}
