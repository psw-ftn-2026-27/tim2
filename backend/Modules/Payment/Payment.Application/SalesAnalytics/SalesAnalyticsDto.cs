namespace Payment.Application.SalesAnalytics;

public sealed record SalesAnalyticsDto(
    int Earnings,
    int SalesCount,
    int RefundsCount,
    double RefundedPercent,
    double AveragePaidPrice,
    List<DailySalesDto> Days,
    List<TourSalesDto> TopTours,
    List<PriceRangeSalesDto> PriceRanges,
    List<DurationSalesDto> Durations);
