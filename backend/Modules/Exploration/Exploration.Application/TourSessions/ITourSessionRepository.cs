using Exploration.Domain.TourSessions;

namespace Exploration.Application.TourSessions;

public interface ITourSessionRepository
{
    Task<TourSession?> GetActiveByTouristAsync(Guid touristId);
    Task<TourSession?> GetActiveByTouristAndTourAsync(Guid touristId, Guid tourId);
    Task<TourSession?> GetLatestByTouristAndTourAsync(Guid touristId, Guid tourId);
    Task<TourSession?> GetOfTouristAsync(Guid touristId, Guid sessionId);
    void Add(TourSession session);
}
