using Exploration.Domain.TourSessions;

namespace Exploration.Application.TourSessionHistory;

// The key points come in the author's order, so together they are also the planned path of the tour.
public sealed record TourSessionDetailsDto(
    Guid Id,
    string TourName,
    TourSessionStatus Status,
    DateTime StartedAt,
    double DurationSeconds,
    double CompletedPercentage,
    double TraveledMeters,
    List<TourSessionKeyPointDto> KeyPoints,
    List<RecordedPositionDto> RecordedPositions);
