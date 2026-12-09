namespace Payment.Application.PurchaseViewing;

// CouponCode and CouponDiscount are null when no coupon discounted the tour.
public sealed record PurchasedTourDto(Guid TourId, string Name, int Price, DateTime PurchasedAt, string? CouponCode, int? CouponDiscount);
