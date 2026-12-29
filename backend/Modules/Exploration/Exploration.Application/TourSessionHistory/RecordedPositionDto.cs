namespace Exploration.Application.TourSessionHistory;

public sealed record RecordedPositionDto(
    double Latitude,
    double Longitude,
    DateTime RecordedAt);
