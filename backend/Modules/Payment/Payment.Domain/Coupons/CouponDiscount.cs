namespace Payment.Domain.Coupons;

// The discount a coupon gives one tour, with the coupon's code, so a purchase can record both together.
public sealed record CouponDiscount(string Code, Guid EntityId, string Name, int Amount);
