namespace Payment.Contracts;

public sealed record ProductDiscount(Guid ProductId, int Percent, int DiscountedPrice);
