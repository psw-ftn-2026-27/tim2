namespace Exploration.Application.KeyPointAuthoring;

public sealed record TourSourceZoneDto(
    int Row,
    int Column,
    double SouthLatitude,
    double NorthLatitude,
    double WestLongitude,
    double EastLongitude);
