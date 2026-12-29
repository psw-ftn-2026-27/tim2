using Exploration.Application.TourExecution;
using Exploration.Application.TourSessionHistory;
using Exploration.Application.TourStatistics;

namespace Exploration.Application.TourSessions;

public interface ITourSessionReadRepository
{
    Task<TourProgressDto?> GetTourProgressAsync(Guid touristId, Guid tourId);
    Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds);
    Task<TourStatisticsDto?> GetTourStatisticsAsync(Guid tourId, Guid authorId);
    Task<List<TourSessionSummaryDto>> GetSessionsOfTouristAsync(Guid touristId);
    Task<TourSessionDetailsDto?> GetSessionDetailsAsync(Guid touristId, Guid sessionId);
}
