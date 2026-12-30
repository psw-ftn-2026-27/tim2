using Exploration.Application.TourExecution;
using Exploration.Application.TourSessionHistory;
using Exploration.Application.TourStatistics;
using Shared.Domain;

namespace Exploration.Application.TourSessions;

public interface ITourSessionReadRepository
{
    Task<TourProgressDto?> GetTourProgressAsync(Guid touristId, Guid tourId);
    Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds);
    Task<TourStatisticsDto?> GetTourStatisticsAsync(Guid tourId, Guid authorId);
    Task<PageResult<TourSessionSummaryDto>> GetSessionsOfTouristAsync(Guid touristId, int page, int pageSize);
    Task<TourSessionDetailsDto?> GetSessionDetailsAsync(Guid touristId, Guid sessionId);
    Task<TourSessionStatisticsDto> GetStatisticsOfTouristAsync(Guid touristId);
    Task<Guid?> GetResumableSessionIdAsync(Guid touristId, Guid tourId, DateTime abandonedSince);
}
