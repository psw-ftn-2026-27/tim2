namespace Payment.Domain.PriceHistories;

// The days of a price history on which one discount applied, both ends inclusive.
public sealed record DiscountedDays(DateOnly From, DateOnly To, int Percent);
