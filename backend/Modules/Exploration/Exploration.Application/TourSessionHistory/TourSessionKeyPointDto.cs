namespace Exploration.Application.TourSessionHistory;

public sealed record TourSessionKeyPointDto(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    TourSessionKeyPointState State,
    DateTime? ReachedAt);
