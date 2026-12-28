namespace Payment.Application.PriceHistoryViewing;

// The days on which one discount applied, both ends inclusive.
public sealed record DiscountedDaysDto(DateOnly From, DateOnly To, int Percent);
