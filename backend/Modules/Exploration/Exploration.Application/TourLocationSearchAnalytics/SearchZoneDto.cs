namespace Exploration.Application.TourLocationSearchAnalytics;

public sealed record SearchZoneDto(
    int Row,
    int Column,
    double SouthLatitude,
    double NorthLatitude,
    double WestLongitude,
    double EastLongitude,
    int SearchCount,
    double AverageResultCount);
