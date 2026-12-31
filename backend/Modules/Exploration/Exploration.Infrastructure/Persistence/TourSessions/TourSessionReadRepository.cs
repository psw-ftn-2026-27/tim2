using Exploration.Application.TourExecution;
using Exploration.Application.TourSessionHistory;
using Exploration.Application.TourSessions;
using Exploration.Application.TourStatistics;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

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

    // Reading the rows and deriving the numbers live in their own classes, next to this one.
    public Task<TourStatisticsDto?> GetTourStatisticsAsync(Guid tourId, Guid authorId)
    {
        return TourStatisticsReader.ReadAsync(_dbContext, tourId, authorId);
    }

    public Task<PageResult<TourSessionSummaryDto>> GetSessionsOfTouristAsync(Guid touristId, int page, int pageSize)
    {
        return TourSessionHistoryReader.ReadSessionsAsync(_dbContext, touristId, page, pageSize);
    }

    public Task<TourSessionDetailsDto?> GetSessionDetailsAsync(Guid touristId, Guid sessionId)
    {
        return TourSessionHistoryReader.ReadDetailsAsync(_dbContext, touristId, sessionId);
    }

    public Task<TourSessionStatisticsDto> GetStatisticsOfTouristAsync(Guid touristId)
    {
        return TourSessionStatisticsReader.ReadAsync(_dbContext, touristId);
    }

    // The tourist's latest session of the tour, when it was abandoned since the given time (P1, P2) and the
    // tourist has no active session (P3). It only hints what to offer; the resume command checks the rules again.
    public Task<Guid?> GetResumableSessionIdAsync(Guid touristId, Guid tourId, DateTime abandonedSince)
    {
        return _dbContext.TourSessions
            .Where(session => session.TouristId == touristId && session.TourId == tourId)
            .OrderByDescending(session => session.StartedAt)
            .Take(1)
            .Where(session => session.Status == TourSessionStatus.Abandoned && session.AbandonedAt >= abandonedSince)
            .Where(session => !_dbContext.TourSessions.Any(other =>
                other.TouristId == touristId && other.Status == TourSessionStatus.Active))
            .Select(session => (Guid?)session.Id)
            .FirstOrDefaultAsync();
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
}
