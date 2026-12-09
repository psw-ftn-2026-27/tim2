namespace Payment.Application.DiscountManagement;

// Purchases of the discounted products during the discount, and during the same number of days
// right before it started.
public sealed record DiscountSalesDto(int During, int Before);
