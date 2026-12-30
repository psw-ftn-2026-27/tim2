namespace Exploration.Application.TourLocationSearchAnalytics;

// The coverage is null when no tour covers the zone in the period.
public sealed record ZoneDetailsDto(
    int SearchCount,
    List<DifficultyCountDto> MostCommonDifficulties,
    List<TagCountDto> MostCommonTags,
    List<WeeklySearchCountDto> Weeks,
    ZoneCoverageDto? Coverage);
