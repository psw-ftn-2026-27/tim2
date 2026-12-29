using Exploration.Domain.TourSessions;

namespace Exploration.Application.TourSessionHistory;

// The key points come in the author's order, so together they are also the planned path of the tour.
// The tour id leads to the page of the active session after resuming; CanResume only hints whether to offer
// resuming, because the resume command checks the rules again.
public sealed record TourSessionDetailsDto(
    Guid Id,
    Guid TourId,
    string TourName,
    TourSessionStatus Status,
    DateTime StartedAt,
    double DurationSeconds,
    double CompletedPercentage,
    double TraveledMeters,
    List<TourSessionKeyPointDto> KeyPoints,
    List<RecordedPositionDto> RecordedPositions,
    bool CanResume);
