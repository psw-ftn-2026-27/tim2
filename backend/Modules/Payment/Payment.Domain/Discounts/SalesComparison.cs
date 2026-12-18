namespace Payment.Domain.Discounts;

// The days whose purchases count as sales during a discount, and the days they are compared with.
public sealed record SalesComparison(DiscountPeriod During, DiscountPeriod Before);
