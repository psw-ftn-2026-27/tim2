namespace Payment.Application.SalesAnalytics;

// SalesCount counts every purchase of the tour; KeptCount and Earnings only those not refunded.
public sealed record TourSalesDto(Guid TourId, string Name, int SalesCount, int KeptCount, int Earnings);
