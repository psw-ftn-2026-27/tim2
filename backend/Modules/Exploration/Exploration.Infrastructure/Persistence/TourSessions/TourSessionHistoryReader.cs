using Exploration.Application.TourSessionHistory;
using Exploration.Domain.TourSessions;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Reads a tourist's own sessions (P2) as rows and derives their duration, percentage and key point states.
internal static class TourSessionHistoryReader
{
    // The latest session comes first; the id settles a tie, so a session never moves between pages.
    public static async Task<PageResult<TourSessionSummaryDto>> ReadSessionsAsync(
        ExplorationDbContext dbContext, Guid touristId, int page, int pageSize)
    {
        var sessions = dbContext.TourSessions.Where(session => session.TouristId == touristId);

        var totalCount = await sessions.CountAsync();
        var rows = await sessions
            .OrderByDescending(session => session.StartedAt)
            .ThenBy(session => session.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Join(dbContext.Tours, session => session.TourId, tour => tour.Id, (session, tour) => new TourSessionHistoryRow(
                session.Id,
                tour.Id,
                tour.Name,
                session.Status,
                session.StartedAt,
                session.LastActivityAt,
                session.ActiveSince,
                session.AccumulatedActiveDuration,
                tour.KeyPoints.Count(keyPoint => session.CompletedKeyPoints.Any(completion => completion.KeyPointId == keyPoint.Id)),
                tour.KeyPoints.Count))
            .ToListAsync();

        return new PageResult<TourSessionSummaryDto>(rows.Select(ToSummary).ToList(), totalCount);
    }

    // Another tourist's session is not found, the same as a session that does not exist (P2).
    public static async Task<TourSessionDetailsDto?> ReadDetailsAsync(ExplorationDbContext dbContext, Guid touristId, Guid sessionId)
    {
        var row = await dbContext.TourSessions
            .Where(session => session.Id == sessionId && session.TouristId == touristId)
            .Join(dbContext.Tours, session => session.TourId, tour => tour.Id, (session, tour) => new TourSessionDetailsRow(
                new TourSessionHistoryRow(
                    session.Id,
                    tour.Id,
                    tour.Name,
                    session.Status,
                    session.StartedAt,
                    session.LastActivityAt,
                    session.ActiveSince,
                    session.AccumulatedActiveDuration,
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
            row.Session.TourId,
            summary.TourName,
            summary.Status,
            summary.StartedAt,
            summary.DurationSeconds,
            summary.CompletedPercentage,
            row.TraveledMeters,
            row.KeyPoints.Select(keyPoint => ToKeyPoint(keyPoint, row.Session.Status, row.Completions)).ToList(),
            row.RecordedPositions,
            false);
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

    // Only the active periods count (P7). A completed or abandoned session has added all of them up; an active
    // one adds the current period until its last activity, and without any activity the period has lasted nothing yet.
    private static double DurationSeconds(TourSessionHistoryRow row)
    {
        if (row.Status != TourSessionStatus.Active)
        {
            return row.AccumulatedActiveDuration.TotalSeconds;
        }

        var lastActivity = row.LastActivityAt ?? row.ActiveSince;
        return (row.AccumulatedActiveDuration + (lastActivity - row.ActiveSince)).TotalSeconds;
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
