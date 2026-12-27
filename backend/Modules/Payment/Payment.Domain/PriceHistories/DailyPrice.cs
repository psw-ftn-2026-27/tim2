namespace Payment.Domain.PriceHistories;

public sealed record DailyPrice(DateOnly Day, int Price);
