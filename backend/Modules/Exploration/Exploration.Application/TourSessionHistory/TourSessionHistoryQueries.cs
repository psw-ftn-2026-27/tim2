using Exploration.Application.TourSessions;
using Exploration.Domain.TourSessions;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSessionHistory;

public sealed class TourSessionHistoryQueries
{
    private readonly ITourSessionReadRepository _sessionReadRepository;

    public TourSessionHistoryQueries(ITourSessionReadRepository sessionReadRepository)
    {
        _sessionReadRepository = sessionReadRepository;
    }

    public Task<PageResult<TourSessionSummaryDto>> GetMySessionsAsync(Guid touristId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _sessionReadRepository.GetSessionsOfTouristAsync(touristId, page, pageSize);
    }

    // Covers all the tourist's sessions, so it does not depend on a page of GetMySessionsAsync.
    public Task<TourSessionStatisticsDto> GetMyStatisticsAsync(Guid touristId)
    {
        return _sessionReadRepository.GetStatisticsOfTouristAsync(touristId);
    }

    // Another tourist's session gives the same answer as a session that does not exist (P2).
    // Resuming is offered only for the session that the tour's resumable session is.
    public async Task<TourSessionDetailsDto> GetSessionDetailsAsync(Guid touristId, Guid sessionId)
    {
        var details = await _sessionReadRepository.GetSessionDetailsAsync(touristId, sessionId);
        if (details is null)
        {
            throw new NotFoundException($"Tour session {sessionId} does not exist.");
        }

        var resumableSessionId = await _sessionReadRepository.GetResumableSessionIdAsync(
            touristId, details.TourId, DateTime.UtcNow - TourSession.ResumeWindow);
        return details with { CanResume = resumableSessionId == details.Id };
    }
}
