using Microsoft.EntityFrameworkCore;
using Payment.Domain.TourPurchaseTokens;
using Payment.Application.PurchaseViewing;
using Payment.Application.SalesAnalytics;
using Payment.Application.TourPurchaseTokens;
using Payment.Domain.SalesAnalytics;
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
                token.Price - token.GiftCardAmount,
                token.PurchasedAt,
                token.PurchasedAt.AddDays(TourPurchaseToken.RefundDays),
                token.RefundedAt,
                token.IsReducedPrice,
                false))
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

    // A day's sales are the purchases made that day, its earnings come from those not refunded, and
    // its refunds are the refunds made that day, whenever their purchase was made.
    public async Task<List<DailySalesDto>> GetDailySalesAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds)
    {
        var purchaseDays = await GetPurchaseDaysAsync(period, tourIds);
        var refundDays = await GetRefundDaysAsync(period, tourIds);

        return purchaseDays.Concat(refundDays)
            .GroupBy(day => day.Day)
            .OrderBy(day => day.Key)
            .Select(day => new DailySalesDto(
                day.Key,
                day.Sum(part => part.Earnings),
                day.Sum(part => part.SalesCount),
                day.Sum(part => part.RefundsCount)))
            .ToList();
    }

    // Each day with purchases, without its refunds.
    private Task<List<DailySalesDto>> GetPurchaseDaysAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds)
    {
        var start = period.Start();
        var end = period.End();

        return _dbContext.TourPurchaseTokens
            .Where(token => tourIds.Contains(token.TourId) && token.PurchasedAt >= start && token.PurchasedAt < end)
            .GroupBy(token => DateOnly.FromDateTime(token.PurchasedAt))
            .Select(day => new DailySalesDto(day.Key, day.Sum(token => token.RefundedAt == null ? token.Price : 0), day.Count(), 0))
            .ToListAsync();
    }

    // Each day with refunds, without its purchases.
    private Task<List<DailySalesDto>> GetRefundDaysAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds)
    {
        var start = period.Start();
        var end = period.End();

        return _dbContext.TourPurchaseTokens
            .Where(token => tourIds.Contains(token.TourId) && token.RefundedAt >= start && token.RefundedAt < end)
            .GroupBy(token => DateOnly.FromDateTime(token.RefundedAt!.Value))
            .Select(day => new DailySalesDto(day.Key, 0, 0, day.Count()))
            .ToListAsync();
    }

    public Task<List<TourSalesDto>> GetTourSalesAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds)
    {
        var start = period.Start();
        var end = period.End();

        return _dbContext.TourPurchaseTokens
            .Where(token => tourIds.Contains(token.TourId) && token.PurchasedAt >= start && token.PurchasedAt < end)
            .GroupBy(token => token.TourId)
            // EF can order by the fields of an anonymous type, but not of a record built by its
            // constructor, so the DTO is made after ordering.
            .Select(tour => new
            {
                TourId = tour.Key,
                Name = tour.Max(token => token.Name)!,
                SalesCount = tour.Count(),
                KeptCount = tour.Count(token => token.RefundedAt == null),
                Earnings = tour.Sum(token => token.RefundedAt == null ? token.Price : 0),
            })
            .OrderByDescending(tour => tour.KeptCount)
            .ThenByDescending(tour => tour.Earnings)
            .ThenBy(tour => tour.Name)
            .Select(tour => new TourSalesDto(tour.TourId, tour.Name, tour.SalesCount, tour.KeptCount, tour.Earnings))
            .ToListAsync();
    }

    public Task<List<PriceSalesDto>> GetKeptSalesByPriceAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds)
    {
        var start = period.Start();
        var end = period.End();

        return _dbContext.TourPurchaseTokens
            .Unrefunded()
            .Where(token => tourIds.Contains(token.TourId) && token.PurchasedAt >= start && token.PurchasedAt < end)
            .GroupBy(token => token.Price)
            .Select(price => new PriceSalesDto(price.Key, price.Count()))
            .ToListAsync();
    }
}
