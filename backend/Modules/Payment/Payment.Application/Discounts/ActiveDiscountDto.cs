namespace Payment.Application.Discounts;

// One product of a discount that applies today; shared by the browsing and shopping reads.
public sealed record ActiveDiscountDto(Guid ProductEntityId, int DiscountPercent);
