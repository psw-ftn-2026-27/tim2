using Exploration.Application.TourSessions;
using Exploration.Domain.TourSessions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSessions;

internal sealed class TourSessionRepository : ITourSessionRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourSessionRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourSession?> GetActiveByTouristAsync(Guid touristId)
    {
        return _dbContext.TourSessions.FirstOrDefaultAsync(session =>
            session.TouristId == touristId && session.Status == TourSessionStatus.Active);
    }

    public Task<TourSession?> GetActiveByTouristAndTourAsync(Guid touristId, Guid tourId)
    {
        return _dbContext.TourSessions.FirstOrDefaultAsync(session =>
            session.TouristId == touristId && session.TourId == tourId && session.Status == TourSessionStatus.Active);
    }

    // The most recently started session, whatever its status.
    public Task<TourSession?> GetLatestByTouristAndTourAsync(Guid touristId, Guid tourId)
    {
        return _dbContext.TourSessions
            .Where(session => session.TouristId == touristId && session.TourId == tourId)
            .OrderByDescending(session => session.StartedAt)
            .FirstOrDefaultAsync();
    }

    // Another tourist's session is not found, the same as a session that does not exist.
    public Task<TourSession?> GetOfTouristAsync(Guid touristId, Guid sessionId)
    {
        return _dbContext.TourSessions.FirstOrDefaultAsync(session =>
            session.Id == sessionId && session.TouristId == touristId);
    }

    public void Add(TourSession session)
    {
        _dbContext.TourSessions.Add(session);
    }
}
