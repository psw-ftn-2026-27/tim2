using Microsoft.EntityFrameworkCore;
using Payment.Application.GiftCards;
using Payment.Application.Shopping;

namespace Payment.Infrastructure.Persistence.GiftCards;

internal sealed class GiftCardReadRepository : IGiftCardReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public GiftCardReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<UsableGiftCardDto>> GetUsableByRecipientAsync(Guid recipientId, DateTime now)
    {
        return _dbContext.GiftCards
            .Where(giftCard => giftCard.RecipientId == recipientId && giftCard.UsedAt == null && giftCard.ExpiresAt >= now)
            .OrderBy(giftCard => giftCard.ExpiresAt)
            .Select(giftCard => new UsableGiftCardDto(giftCard.Id, giftCard.Amount, giftCard.ExpiresAt))
            .ToListAsync();
    }
}
