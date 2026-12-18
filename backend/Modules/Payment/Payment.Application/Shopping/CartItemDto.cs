namespace Payment.Application.Shopping;

// Price is the price the tour had when it was added to the cart. DiscountPercent and
// DiscountedPrice are null while the tour is not on discount.
public sealed record CartItemDto(Guid TourId, string Name, int Price, int? DiscountPercent, int? DiscountedPrice);
