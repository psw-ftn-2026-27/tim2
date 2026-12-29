namespace Exploration.Application.TourLocationSearchAnalytics;

// One of the two prices may be missing, but not both.
public sealed record PriceRangeCountDto(int? MinPrice, int? MaxPrice, int SearchCount);
