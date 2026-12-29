using Exploration.Domain.TourSessions;

namespace Exploration.Application.TourSessionHistory;

public sealed record TourSessionSummaryDto(
    Guid Id,
    string TourName,
    TourSessionStatus Status,
    DateTime StartedAt,
    double DurationSeconds,
    double CompletedPercentage);
