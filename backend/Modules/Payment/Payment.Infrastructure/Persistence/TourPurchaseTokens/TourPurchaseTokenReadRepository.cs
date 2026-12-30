using Microsoft.EntityFrameworkCore;
using Payment.Domain.TourPurchaseTokens;
using Payment.Application.BudgetRecommending;
using Payment.Application.PurchaseViewing;
using Payment.Application.TourPurchaseTokens;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.TourPurchaseTokens;

internal sealed class TourPurchaseTokenReadRepository : ITourPurchaseTokenReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public TourPurchaseTokenReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<PurchasedTourDto>> GetByBuyerIdAsync(Guid buyerId, int page, int pageSize)
    {
        var tokens = _dbContext.TourPurchaseTokens
            .Where(token => token.BuyerId == buyerId)
            .OrderByDescending(token => token.PurchasedAt);

        var totalCount = await tokens.CountAsync();
        var items = await tokens
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(token => new PurchasedTourDto(
                token.TourId,
                token.Name,
                token.Price,
                // PaidPrice: the price after the coupon, Price - (CouponDiscount ?? 0), less the gift
                // card's part. The same price after the coupon is in the three sales analytics queries;
                // a change to it is made in all of them.
                token.Price - token.GiftCardAmount - (token.CouponDiscount ?? 0),
                token.PurchasedAt,
                token.PurchasedAt.AddDays(TourPurchaseToken.RefundDays),
                token.RefundedAt,
                token.IsReducedPrice,
                false,
                token.CouponCode,
                token.CouponDiscount))
            .ToListAsync();

        return new PageResult<PurchasedTourDto>(items, totalCount);
    }

    public Task<bool> ExistsAsync(Guid buyerId, Guid tourId)
    {
        return _dbContext.TourPurchaseTokens
            .Unrefunded()
            .AnyAsync(token => token.BuyerId == buyerId && token.TourId == tourId);
    }

    // Purchases of the given tours on the given days, both included; a day runs from UTC midnight
    // to the next, like every timestamp in the backend.
    public Task<int> CountPurchasesAsync(IReadOnlyList<Guid> tourIds, DateOnly from, DateOnly to)
    {
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        return _dbContext.TourPurchaseTokens
            .CountAsync(token => tourIds.Contains(token.TourId) && token.PurchasedAt >= start && token.PurchasedAt < end);
    }

    public Task<List<BudgetPurchaseDto>> GetUnrefundedForBudgetAsync(Guid buyerId)
    {
        return _dbContext.TourPurchaseTokens
            .Unrefunded()
            .Where(token => token.BuyerId == buyerId)
            .OrderByDescending(token => token.PurchasedAt)
            // The price after the coupon, as in PaidPrice, but with the gift card's part: the tour cost that much.
            .Select(token => new BudgetPurchaseDto(token.TourId, token.Name, token.Price - (token.CouponDiscount ?? 0), token.PurchasedAt))
            .ToListAsync();
    }

    // Every bought tour, not only the most bought: whether one fits in a budget is decided after its
    // price is known, so a limit here could leave out the cheaper tours that do.
    public Task<List<PopularTourDto>> GetMostPurchasedAsync(IReadOnlyList<Guid> excludedTourIds)
    {
        return _dbContext.TourPurchaseTokens
            .Unrefunded()
            .Where(token => !excludedTourIds.Contains(token.TourId))
            .GroupBy(token => token.TourId)
            // Ordered before the projection: EF cannot order by a property of a DTO built in a constructor.
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Select(group => new PopularTourDto(group.Key, group.Count()))
            .ToListAsync();
    }
}
