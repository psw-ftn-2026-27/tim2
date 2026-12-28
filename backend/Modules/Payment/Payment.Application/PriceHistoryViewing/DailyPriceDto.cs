namespace Payment.Application.PriceHistoryViewing;

public sealed record DailyPriceDto(DateOnly Day, int Price);
