namespace Payment.Domain.Coupons;

public sealed record CouponDiscount(Guid EntityId, string Name, int Amount);
