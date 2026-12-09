using Microsoft.EntityFrameworkCore;
using Payment.Application.SalesAnalytics;
using Payment.Domain.SalesAnalytics;
using Payment.Infrastructure.Persistence.TourPurchaseTokens;

namespace Payment.Infrastructure.Persistence.SalesAnalytics;

internal sealed class SalesAnalyticsReadRepository : ISalesAnalyticsReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public SalesAnalyticsReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // A purchase earns its price after the coupon, Price - (CouponDiscount ?? 0); the part a gift
    // card paid still counts, because the author earns it. The database computes it, so the formula
    // is written in each of the three queries below and next to PaidPrice in
    // TourPurchaseTokenReadRepository; a change to it is made in all four places.
    // A day's sales are the purchases made that day, its earnings come from those not refunded,
    // and its refunds are the refunds made that day, whenever their purchase was made. Days are
    // UTC days; they are cut from the UTC timestamps here and not in SQL, where a date would follow
    // the time zone of the database session.
    public async Task<List<DailySalesDto>> GetDailySalesAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds)
    {
        var start = period.Start();
        var end = period.End();

        var purchases = await _dbContext.TourPurchaseTokens
            .Where(token => tourIds.Contains(token.TourId) && token.PurchasedAt >= start && token.PurchasedAt < end)
            .Select(token => new
            {
                token.PurchasedAt,
                Earnings = token.RefundedAt == null ? token.Price - (token.CouponDiscount ?? 0) : 0,
            })
            .ToListAsync();
        var refunds = await _dbContext.TourPurchaseTokens
            .Where(token => tourIds.Contains(token.TourId) && token.RefundedAt >= start && token.RefundedAt < end)
            .Select(token => token.RefundedAt!.Value)
            .ToListAsync();

        return purchases.Select(purchase => new DailySalesDto(UtcDay(purchase.PurchasedAt), purchase.Earnings, 1, 0))
            .Concat(refunds.Select(refundedAt => new DailySalesDto(UtcDay(refundedAt), 0, 0, 1)))
            .GroupBy(day => day.Day)
            .OrderBy(day => day.Key)
            .Select(day => new DailySalesDto(
                day.Key,
                day.Sum(part => part.Earnings),
                day.Sum(part => part.SalesCount),
                day.Sum(part => part.RefundsCount)))
            .ToList();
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
                Earnings = tour.Sum(token => token.RefundedAt == null ? token.Price - (token.CouponDiscount ?? 0) : 0),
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
            .GroupBy(token => token.Price - (token.CouponDiscount ?? 0))
            .Select(price => new PriceSalesDto(price.Key, price.Count()))
            .ToListAsync();
    }

    private static DateOnly UtcDay(DateTime utcMoment)
    {
        return DateOnly.FromDateTime(utcMoment.ToUniversalTime());
    }
}
