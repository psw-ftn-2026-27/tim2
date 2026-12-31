namespace Exploration.Application.TourLocationSearchAnalytics;

// The average is null when the area has no searches in the period.
// The zones are the highlighted and the covered zones of the area, each listed once.
public sealed record LocationSearchAnalyticsDto(
    int SearchCount,
    double? AverageResultCount,
    List<DifficultyCountDto> MostCommonDifficulties,
    List<TagCountDto> MostCommonTags,
    List<PriceRangeCountDto> MostCommonPriceRanges,
    List<SearchZoneDto> Zones);
