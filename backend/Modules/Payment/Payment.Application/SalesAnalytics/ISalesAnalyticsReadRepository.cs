using Payment.Domain.SalesAnalytics;

namespace Payment.Application.SalesAnalytics;

// Sales of the given tours in a period, read from the tour purchases.
public interface ISalesAnalyticsReadRepository
{
    // Only the days of the period with a purchase or a refund.
    Task<List<DailySalesDto>> GetDailySalesAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds);
    // Every tour bought in the period, most kept purchases first.
    Task<List<TourSalesDto>> GetTourSalesAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds);
    Task<List<PriceSalesDto>> GetKeptSalesByPriceAsync(SalesPeriod period, IReadOnlyList<Guid> tourIds);
}
