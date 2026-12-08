namespace Payment.Application.DiscountBrowsing;

public sealed record DiscountedTourDto(Guid TourId, string Name, int Price, int DiscountPercent, int DiscountedPrice);
