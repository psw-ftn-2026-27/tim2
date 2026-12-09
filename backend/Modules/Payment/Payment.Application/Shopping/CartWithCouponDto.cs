namespace Payment.Application.Shopping;

public sealed record CartWithCouponDto(Guid TourId, string TourName, int Discount, int NewTotalPrice);
