namespace Payment.Application.SalesAnalytics;

// How many purchases, not refunded, were made at one price.
public sealed record PriceSalesDto(int Price, int KeptCount);
