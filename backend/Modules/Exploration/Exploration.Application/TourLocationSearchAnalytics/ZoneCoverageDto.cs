namespace Exploration.Application.TourLocationSearchAnalytics;

// The searches of the period split at the first publication of a covering tour: before it, and from it on.
public sealed record ZoneCoverageDto(
    DateTime FirstPublishedAt,
    int SearchCountBeforePublication,
    int SearchCountAfterPublication);
