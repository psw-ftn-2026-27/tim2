using Exploration.Application.Tours;
using Exploration.Application.TourSessions;
using Exploration.Contracts;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourSessionReadRepository _tourSessionReadRepository;

    public ExplorationApi(ITourReadRepository tourReadRepository, ITourSessionReadRepository tourSessionReadRepository)
    {
        _tourReadRepository = tourReadRepository;
        _tourSessionReadRepository = tourSessionReadRepository;
    }

    public Task<PublishedTourSummary?> GetPublishedTourAsync(Guid tourId)
    {
        return _tourReadRepository.GetPublishedSummaryAsync(tourId);
    }

    public Task<List<PublishedTourSummary>> GetPublishedToursByAuthorAsync(Guid authorId)
    {
        return _tourReadRepository.GetPublishedSummariesByAuthorAsync(authorId);
    }

    public Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds)
    {
        return _tourSessionReadRepository.GetStartedTourIdsAsync(touristId, tourIds);
    }

    public Task<List<TourDuration>> GetTourDurationsByAuthorAsync(Guid authorId)
    {
        return _tourReadRepository.GetDurationsByAuthorAsync(authorId);
    }
}
