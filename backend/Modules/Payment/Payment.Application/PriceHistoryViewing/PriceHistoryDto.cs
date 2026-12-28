namespace Payment.Application.PriceHistoryViewing;

public sealed record PriceHistoryDto(int TargetPrice, List<DailyPriceDto> Days, List<DiscountedDaysDto> DiscountedPeriods);
