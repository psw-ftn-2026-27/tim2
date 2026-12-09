namespace Payment.Application.Shopping;

// DiscountPercent and DiscountedPrice are null while the tour is not on discount.
public sealed record TourOfferDto(Guid TourId, string Name, int Price, int? DiscountPercent, int? DiscountedPrice);
