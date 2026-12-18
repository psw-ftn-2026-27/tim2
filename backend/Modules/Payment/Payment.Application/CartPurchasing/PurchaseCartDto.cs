namespace Payment.Application.CartPurchasing;

public sealed record PurchaseCartDto(Guid? GiftCardId, string? CouponCode);
