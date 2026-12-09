namespace Payment.Application.PurchaseViewing;

// CouponCode and CouponDiscount are null when no coupon discounted the tour.
public sealed record PurchasedTourDto(
    Guid TourId,
    string Name,
    int Price,
    int PaidPrice,
    DateTime PurchasedAt,
    DateTime RefundDeadline,
    DateTime? RefundedAt,
    bool IsReducedPrice,
    bool IsStarted,
    string? CouponCode,
    int? CouponDiscount);
