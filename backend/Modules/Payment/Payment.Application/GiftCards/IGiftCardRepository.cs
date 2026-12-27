using Payment.Domain.GiftCards;

namespace Payment.Application.GiftCards;

public interface IGiftCardRepository
{
    Task<GiftCard?> GetByIdAndRecipientAsync(Guid id, Guid recipientId);

    Task<List<GiftCard>> GetBySenderOrRecipientAsync(Guid userId);

    // Valid cards that expire within the notice period and whose recipient has not been told yet.
    Task<List<GiftCard>> GetExpiringWithoutNoticeAsync(DateTime now);

    void Add(GiftCard giftCard);
}
