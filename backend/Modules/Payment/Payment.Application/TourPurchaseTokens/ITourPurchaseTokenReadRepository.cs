using Payment.Application.PurchaseViewing;
using Payment.Application.SalesAnalytics;
using Payment.Domain.SalesAnalytics;
using Shared.Domain;

namespace Payment.Application.TourPurchaseTokens;

public interface ITourPurchaseTokenReadRepository
{
    Task<PageResult<PurchasedTourDto>> GetByBuyerIdAsync(Guid buyerId, int page, int pageSize);
    Task<bool> ExistsAsync(Guid buyerId, Guid tourId);
    Task<int> CountPurchasesAsync(IReadOnlyList<Guid> tourIds, DateOnly from, DateOnly to);

    // Only the days of the period with a purchase or a refund.
    Task<List<DailySalesDto>> GetDailySalesAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds);
    // Every tour bought in the period, most kept purchases first.
    Task<List<TourSalesDto>> GetTourSalesAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds);
    Task<List<PriceSalesDto>> GetKeptSalesByPriceAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds);
}
