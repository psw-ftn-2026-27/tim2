namespace Payment.Application.DiscountBrowsing;

public sealed record DiscountedTourDto(Guid TourId, string Name, int Price, int DiscountedPrice, int Percent);
