using Exploration.Application.TourSessions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSessionHistory;

public sealed class TourSessionHistoryQueries
{
    private readonly ITourSessionReadRepository _sessionReadRepository;

    public TourSessionHistoryQueries(ITourSessionReadRepository sessionReadRepository)
    {
        _sessionReadRepository = sessionReadRepository;
    }

    public Task<List<TourSessionSummaryDto>> GetMySessionsAsync(Guid touristId)
    {
        return _sessionReadRepository.GetSessionsOfTouristAsync(touristId);
    }

    // Another tourist's session gives the same answer as a session that does not exist (P2).
    public async Task<TourSessionDetailsDto> GetSessionDetailsAsync(Guid touristId, Guid sessionId)
    {
        var details = await _sessionReadRepository.GetSessionDetailsAsync(touristId, sessionId);
        if (details is null)
        {
            throw new NotFoundException($"Tour session {sessionId} does not exist.");
        }

        return details;
    }
}
