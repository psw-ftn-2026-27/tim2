namespace Payment.Application.TourPurchaseTokens;

// Price is what the tour cost after a discount and a coupon, a part paid by a gift card included.
public sealed record BudgetPurchaseDto(Guid TourId, string Name, int Price, DateTime PurchasedAt);
