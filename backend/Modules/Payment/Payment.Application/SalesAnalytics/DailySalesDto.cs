namespace Payment.Application.SalesAnalytics;

public sealed record DailySalesDto(DateOnly Day, int Earnings, int SalesCount, int RefundsCount);
