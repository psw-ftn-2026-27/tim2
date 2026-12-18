namespace Payment.Application.CartPricing;

public sealed record CartWithGiftCardDto(int TotalPrice, int Discount, int NewTotalPrice, int ForfeitedAmount);
