using Exploration.Application.TourSessions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourStatistics;

public sealed class TourStatisticsQueries
{
    private readonly ITourSessionReadRepository _sessionReadRepository;

    public TourStatisticsQueries(ITourSessionReadRepository sessionReadRepository)
    {
        _sessionReadRepository = sessionReadRepository;
    }

    // Another author's tour gives the same answer as a tour that does not exist (P1).
    public async Task<TourStatisticsDto> GetTourStatisticsAsync(Guid tourId, Guid authorId)
    {
        var statistics = await _sessionReadRepository.GetTourStatisticsAsync(tourId, authorId);
        if (statistics is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        return statistics;
    }
}
