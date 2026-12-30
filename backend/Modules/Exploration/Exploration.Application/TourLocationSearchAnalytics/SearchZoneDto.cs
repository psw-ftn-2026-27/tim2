namespace Exploration.Application.TourLocationSearchAnalytics;

// A covered zone without searches in the period has a count and an average of 0.
public sealed record SearchZoneDto(
    int Row,
    int Column,
    double SouthLatitude,
    double NorthLatitude,
    double WestLongitude,
    double EastLongitude,
    int SearchCount,
    double AverageResultCount,
    bool IsHighlighted,
    bool IsCovered);
