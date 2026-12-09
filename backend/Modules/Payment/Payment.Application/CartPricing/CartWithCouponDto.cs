namespace Payment.Application.CartPricing;

public sealed record CartWithCouponDto(Guid TourId, string TourName, int Discount, int NewTotalPrice);
