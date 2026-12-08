using Payment.Domain.GiftCards;

namespace Payment.Application.GiftCards;

public interface IGiftCardRepository
{
    Task<GiftCard?> GetByIdAsync(Guid id);

    Task<GiftCard?> GetByIdAndRecipientAsync(Guid id, Guid recipientId);

    Task<List<GiftCard>> GetBySenderOrRecipientAsync(Guid userId);

    void Add(GiftCard giftCard);
}
