using Exploration.Application.TourSessionHistory;
using Exploration.Domain.TourSessions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Reads a tourist's own sessions (P2) as rows and derives their duration, percentage and key point states.
internal static class TourSessionHistoryReader
{
    // The latest session comes first.
    public static async Task<List<TourSessionSummaryDto>> ReadSessionsAsync(ExplorationDbContext dbContext, Guid touristId)
    {
        var rows = await dbContext.TourSessions
            .Where(session => session.TouristId == touristId)
            .OrderByDescending(session => session.StartedAt)
            .Join(dbContext.Tours, session => session.TourId, tour => tour.Id, (session, tour) => new TourSessionHistoryRow(
                session.Id,
                tour.Name,
                session.Status,
                session.StartedAt,
                session.LastActivityAt,
                session.AbandonedAt,
                session.CompletedAt,
                tour.KeyPoints.Count(keyPoint => session.CompletedKeyPoints.Any(completion => completion.KeyPointId == keyPoint.Id)),
                tour.KeyPoints.Count))
            .ToListAsync();

        return rows.Select(ToSummary).ToList();
    }

    // Another tourist's session is not found, the same as a session that does not exist (P2).
    public static async Task<TourSessionDetailsDto?> ReadDetailsAsync(ExplorationDbContext dbContext, Guid touristId, Guid sessionId)
    {
        var row = await dbContext.TourSessions
            .Where(session => session.Id == sessionId && session.TouristId == touristId)
            .Join(dbContext.Tours, session => session.TourId, tour => tour.Id, (session, tour) => new TourSessionDetailsRow(
                new TourSessionHistoryRow(
                    session.Id,
                    tour.Name,
                    session.Status,
                    session.StartedAt,
                    session.LastActivityAt,
                    session.AbandonedAt,
                    session.CompletedAt,
                    tour.KeyPoints.Count(keyPoint => session.CompletedKeyPoints.Any(completion => completion.KeyPointId == keyPoint.Id)),
                    tour.KeyPoints.Count),
                session.TraveledMeters,
                tour.KeyPoints
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => new TourSessionHistoryKeyPointRow(
                        keyPoint.Id, keyPoint.Name, keyPoint.Location.Latitude, keyPoint.Location.Longitude))
                    .ToList(),
                session.CompletedKeyPoints
                    .Select(completion => new TourSessionHistoryCompletionRow(completion.KeyPointId, completion.CompletedAt))
                    .ToList(),
                session.RecordedPositions
                    .Select(position => new RecordedPositionDto(position.Location.Latitude, position.Location.Longitude, position.RecordedAt))
                    .ToList()))
            .FirstOrDefaultAsync();
        if (row is null)
        {
            return null;
        }

        var summary = ToSummary(row.Session);
        return new TourSessionDetailsDto(
            summary.Id,
            summary.TourName,
            summary.Status,
            summary.StartedAt,
            summary.DurationSeconds,
            summary.CompletedPercentage,
            row.TraveledMeters,
            row.KeyPoints.Select(keyPoint => ToKeyPoint(keyPoint, row.Session.Status, row.Completions)).ToList(),
            row.RecordedPositions);
    }

    private static TourSessionSummaryDto ToSummary(TourSessionHistoryRow row)
    {
        return new TourSessionSummaryDto(
            row.Id,
            row.TourName,
            row.Status,
            row.StartedAt,
            DurationSeconds(row),
            CompletedPercentage(row));
    }

    // The session lasts until it was completed, abandoned or last active, whichever it has (P7).
    // A session with none of these has just started, so it has lasted nothing yet.
    private static double DurationSeconds(TourSessionHistoryRow row)
    {
        var end = row.CompletedAt ?? row.AbandonedAt ?? row.LastActivityAt ?? row.StartedAt;
        return (end - row.StartedAt).TotalSeconds;
    }

    // Reached key points out of all key points of the tour (P3).
    private static double CompletedPercentage(TourSessionHistoryRow row)
    {
        return row.KeyPointCount == 0 ? 0 : row.ReachedKeyPointCount * 100.0 / row.KeyPointCount;
    }

    // A key point not reached was missed on an abandoned session (P5) and is still ahead on an active one (P6).
    // A completed session has reached every key point (P4).
    private static TourSessionKeyPointDto ToKeyPoint(
        TourSessionHistoryKeyPointRow keyPoint, TourSessionStatus status, List<TourSessionHistoryCompletionRow> completions)
    {
        var completion = completions.FirstOrDefault(completion => completion.KeyPointId == keyPoint.Id);
        var state = completion is not null
            ? TourSessionKeyPointState.Reached
            : status == TourSessionStatus.Abandoned ? TourSessionKeyPointState.Missed : TourSessionKeyPointState.NotReached;

        return new TourSessionKeyPointDto(keyPoint.Id, keyPoint.Name, keyPoint.Latitude, keyPoint.Longitude, state, completion?.CompletedAt);
    }
}
