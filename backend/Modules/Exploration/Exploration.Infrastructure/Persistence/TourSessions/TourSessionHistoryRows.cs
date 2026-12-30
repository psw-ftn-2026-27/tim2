using Exploration.Application.TourSessionHistory;
using Exploration.Domain.TourSessions;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Plain rows read from the database, so the history is derived without loading aggregates.
internal sealed record TourSessionHistoryRow(
    Guid Id,
    Guid TourId,
    string TourName,
    TourSessionStatus Status,
    DateTime StartedAt,
    DateTime? LastActivityAt,
    DateTime ActiveSince,
    TimeSpan AccumulatedActiveDuration,
    int ReachedKeyPointCount,
    int KeyPointCount);

internal sealed record TourSessionDetailsRow(
    TourSessionHistoryRow Session,
    double TraveledMeters,
    List<TourSessionHistoryKeyPointRow> KeyPoints,
    List<TourSessionHistoryCompletionRow> Completions,
    List<RecordedPositionDto> RecordedPositions);

internal sealed record TourSessionHistoryKeyPointRow(Guid Id, string Name, double Latitude, double Longitude);

internal sealed record TourSessionHistoryCompletionRow(Guid KeyPointId, DateTime CompletedAt);
