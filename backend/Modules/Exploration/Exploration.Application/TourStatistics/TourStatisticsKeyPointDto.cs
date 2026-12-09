namespace Exploration.Application.TourStatistics;

public sealed record TourStatisticsKeyPointDto(
    Guid Id,
    int Order,
    string Name,
    double Latitude,
    double Longitude,
    int ArrivalCount,
    double? ArrivalPercentage,
    double? AverageSecondsFromPreviousKeyPoint,
    bool IsMostCommonAbandonmentPoint);
