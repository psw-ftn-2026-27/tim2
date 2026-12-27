using Microsoft.EntityFrameworkCore;
using Payment.Application.GiftCards;
using Payment.Domain.GiftCards;

namespace Payment.Infrastructure.Persistence.GiftCards;

internal sealed class GiftCardRepository : IGiftCardRepository
{
    private readonly PaymentDbContext _dbContext;

    public GiftCardRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<GiftCard?> GetByIdAndRecipientAsync(Guid id, Guid recipientId)
    {
        return _dbContext.GiftCards.FirstOrDefaultAsync(giftCard => giftCard.Id == id && giftCard.RecipientId == recipientId);
    }

    public Task<List<GiftCard>> GetBySenderOrRecipientAsync(Guid userId)
    {
        return _dbContext.GiftCards
            .Where(giftCard => giftCard.SenderId == userId || giftCard.RecipientId == userId)
            .ToListAsync();
    }

    // The same condition GiftCard.MarkExpiryNoticeSent checks, written so the database filters the rows.
    public Task<List<GiftCard>> GetExpiringWithoutNoticeAsync(DateTime now)
    {
        var noticeEnd = now.AddDays(GiftCard.ExpiryNoticeDays);
        return _dbContext.GiftCards
            .Where(giftCard => giftCard.UsedAt == null && giftCard.ExpiryNoticeSentAt == null
                && now <= giftCard.ExpiresAt && giftCard.ExpiresAt <= noticeEnd)
            .ToListAsync();
    }

    public void Add(GiftCard giftCard)
    {
        _dbContext.GiftCards.Add(giftCard);
    }
}
