namespace Payment.Application.SalesAnalytics;

// MaxMinutes is not included in the group, and is null for the last group.
public sealed record DurationSalesDto(int MinMinutes, int? MaxMinutes, int KeptCount, int Earnings);
