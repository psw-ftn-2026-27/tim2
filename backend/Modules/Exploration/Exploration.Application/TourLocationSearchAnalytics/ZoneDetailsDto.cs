namespace Exploration.Application.TourLocationSearchAnalytics;

public sealed record ZoneDetailsDto(
    int SearchCount,
    List<DifficultyCountDto> MostCommonDifficulties,
    List<TagCountDto> MostCommonTags,
    List<WeeklySearchCountDto> Weeks);
