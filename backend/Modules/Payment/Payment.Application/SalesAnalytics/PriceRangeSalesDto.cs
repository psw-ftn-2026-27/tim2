namespace Payment.Application.SalesAnalytics;

public sealed record PriceRangeSalesDto(int From, int To, int KeptCount, int Earnings);
