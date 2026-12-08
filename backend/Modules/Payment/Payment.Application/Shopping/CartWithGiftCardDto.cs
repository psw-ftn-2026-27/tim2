namespace Payment.Application.Shopping;

public sealed record CartWithGiftCardDto(int TotalPrice, int Discount, int NewTotalPrice, int ForfeitedAmount);
