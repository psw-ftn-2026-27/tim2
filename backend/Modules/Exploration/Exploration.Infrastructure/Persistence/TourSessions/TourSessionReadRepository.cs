using Exploration.Application.TourExecution;
using Exploration.Application.TourSessions;
using Exploration.Application.TourStatistics;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSessions;

internal sealed class TourSessionReadRepository : ITourSessionReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourSessionReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The tourist's latest session for the tour, whatever its status, so a completed tour is shown as completed.
    // Secrets come only with completed key points (P4); a completed tour has no next key point left.
    public Task<TourProgressDto?> GetTourProgressAsync(Guid touristId, Guid tourId)
    {
        var sessions = _dbContext.TourSessions
            .Where(session => session.TouristId == touristId && session.TourId == tourId)
            .OrderByDescending(session => session.StartedAt);
        return ProjectToProgress(sessions, _dbContext.Tours).FirstOrDefaultAsync();
    }

    // Any session counts, whatever its status: a tour the tourist ever started stays started.
    public Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds)
    {
        return _dbContext.TourSessions
            .Where(session => session.TouristId == touristId && tourIds.Contains(session.TourId))
            .Select(session => session.TourId)
            .Distinct()
            .ToListAsync();
    }

    // The tour is found only for its author (P1). Its sessions are read as plain rows and the statistics are
    // derived from them here: only sessions with a known outcome feed arrivals, percentages and averages (P3, P5),
    // and without such sessions percentages and averages stay null (P11).
    public async Task<TourStatisticsDto?> GetTourStatisticsAsync(Guid tourId, Guid authorId)
    {
        var tour = await _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => new TourRow(
                tour.Name,
                tour.KeyPoints
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => new KeyPointRow(
                        keyPoint.Id,
                        keyPoint.Order,
                        keyPoint.Name,
                        keyPoint.Location.Latitude,
                        keyPoint.Location.Longitude))
                    .ToList()))
            .FirstOrDefaultAsync();
        if (tour is null)
        {
            return null;
        }

        var sessions = await _dbContext.TourSessions
            .Where(session => session.TourId == tourId)
            .Select(session => new SessionRow(
                session.Status,
                session.StartedAt,
                session.CompletedAt,
                session.CompletedKeyPoints
                    .Select(completion => new CompletionRow(completion.KeyPointId, completion.CompletedAt))
                    .ToList()))
            .ToListAsync();

        return ToStatistics(tour, sessions);
    }

    // All sessions count as started (P2). The average duration comes only from completed sessions (P4).
    // An abandoned session is abandoned after the last key point it reached, or before the first one (P7, P10).
    private static TourStatisticsDto ToStatistics(TourRow tour, List<SessionRow> sessions)
    {
        var finished = sessions.Where(session => session.Status != TourSessionStatus.Active).ToList();
        var completed = sessions.Where(session => session.Status == TourSessionStatus.Completed).ToList();
        var abandonmentPoints = sessions
            .Where(session => session.Status == TourSessionStatus.Abandoned)
            .Select(session => LastReachedKeyPoint(session, tour.KeyPoints)?.Id)
            .ToList();
        var abandonmentsPerKeyPoint = abandonmentPoints
            .Where(keyPointId => keyPointId is not null)
            .GroupBy(keyPointId => keyPointId!.Value)
            .ToDictionary(group => group.Key, group => group.Count());
        var mostAbandonments = abandonmentsPerKeyPoint.Values.DefaultIfEmpty(0).Max();

        return new TourStatisticsDto(
            tour.Name,
            sessions.Count,
            completed.Count,
            abandonmentPoints.Count,
            sessions.Count(session => session.Status == TourSessionStatus.Active),
            completed.Count == 0
                ? null
                : completed.Average(session => (session.CompletedAt!.Value - session.StartedAt).TotalSeconds),
            abandonmentPoints.Count(keyPointId => keyPointId is null),
            tour.KeyPoints
                .Select(keyPoint => ToKeyPointStatistics(
                    keyPoint,
                    tour.KeyPoints,
                    finished,
                    abandonmentsPerKeyPoint.GetValueOrDefault(keyPoint.Id),
                    mostAbandonments))
                .ToList());
    }

    // Every key point tied for the most abandonments is marked; when no session was abandoned after
    // a key point, none is marked (P8, P9).
    private static TourStatisticsKeyPointDto ToKeyPointStatistics(KeyPointRow keyPoint, List<KeyPointRow> keyPoints,
        List<SessionRow> finished, int abandonments, int mostAbandonments)
    {
        var arrived = finished
            .Where(session => session.Completions.Any(completion => completion.KeyPointId == keyPoint.Id))
            .ToList();

        return new TourStatisticsKeyPointDto(
            keyPoint.Id,
            keyPoint.Order,
            keyPoint.Name,
            keyPoint.Latitude,
            keyPoint.Longitude,
            arrived.Count,
            finished.Count == 0 ? null : arrived.Count * 100.0 / finished.Count,
            arrived.Count == 0 ? null : arrived.Average(session => SecondsFromPreviousKeyPoint(session, keyPoint, keyPoints)),
            abandonments > 0 && abandonments == mostAbandonments);
    }

    // For the first key point the time is measured from the start of the session (P6).
    private static double SecondsFromPreviousKeyPoint(SessionRow session, KeyPointRow keyPoint, List<KeyPointRow> keyPoints)
    {
        var earlierKeyPoints = keyPoints.Where(earlier => earlier.Order < keyPoint.Order).ToList();
        var previousKeyPoint = LastReachedKeyPoint(session, earlierKeyPoints);
        var previousTime = previousKeyPoint is null ? session.StartedAt : CompletedAt(session, previousKeyPoint);

        return (CompletedAt(session, keyPoint) - previousTime).TotalSeconds;
    }

    private static KeyPointRow? LastReachedKeyPoint(SessionRow session, List<KeyPointRow> keyPoints)
    {
        return keyPoints
            .Where(keyPoint => session.Completions.Any(completion => completion.KeyPointId == keyPoint.Id))
            .MaxBy(keyPoint => keyPoint.Order);
    }

    private static DateTime CompletedAt(SessionRow session, KeyPointRow keyPoint)
    {
        return session.Completions.First(completion => completion.KeyPointId == keyPoint.Id).CompletedAt;
    }

    private static IQueryable<TourProgressDto> ProjectToProgress(IQueryable<TourSession> sessions, IQueryable<Tour> tours)
    {
        return sessions.Join(tours, session => session.TourId, tour => tour.Id, (session, tour) => new TourProgressDto(
            tour.Name,
            session.Status,
            tour.KeyPoints
                .Where(keyPoint => !session.CompletedKeyPoints.Any(completion => completion.KeyPointId == keyPoint.Id))
                .OrderBy(keyPoint => keyPoint.Order)
                .Select(keyPoint => new TourProgressKeyPointDto(keyPoint.Name, keyPoint.Location.Latitude, keyPoint.Location.Longitude))
                .FirstOrDefault(),
            tour.KeyPoints
                .Where(keyPoint => session.CompletedKeyPoints.Any(completion => completion.KeyPointId == keyPoint.Id))
                .OrderBy(keyPoint => keyPoint.Order)
                .Select(keyPoint => new CompletedKeyPointDto(keyPoint.Name, keyPoint.Secret))
                .ToList()));
    }

    private sealed record TourRow(string Name, List<KeyPointRow> KeyPoints);

    private sealed record KeyPointRow(Guid Id, int Order, string Name, double Latitude, double Longitude);

    private sealed record SessionRow(TourSessionStatus Status, DateTime StartedAt, DateTime? CompletedAt, List<CompletionRow> Completions);

    private sealed record CompletionRow(Guid KeyPointId, DateTime CompletedAt);
}
