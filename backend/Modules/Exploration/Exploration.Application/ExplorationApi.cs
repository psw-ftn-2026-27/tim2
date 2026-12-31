using Exploration.Application.TourPreferences;
using Exploration.Application.Tours;
using Exploration.Application.TourSessions;
using Exploration.Contracts;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourSessionReadRepository _tourSessionReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly ITourPreferenceRepository _preferenceRepository;

    public ExplorationApi(
        ITourReadRepository tourReadRepository,
        ITourSessionReadRepository tourSessionReadRepository,
        ITourRepository tourRepository,
        ITourPreferenceRepository preferenceRepository)
    {
        _tourReadRepository = tourReadRepository;
        _tourSessionReadRepository = tourSessionReadRepository;
        _tourRepository = tourRepository;
        _preferenceRepository = preferenceRepository;
    }

    public Task<PublishedTourSummary?> GetPublishedTourAsync(Guid tourId)
    {
        return _tourReadRepository.GetPublishedSummaryAsync(tourId);
    }

    public Task<List<PublishedTourSummary>> GetPublishedToursByAuthorAsync(Guid authorId)
    {
        return _tourReadRepository.GetPublishedSummariesByAuthorAsync(authorId);
    }

    public Task<List<PublishedTourSummary>> GetPublishedToursAsync()
    {
        return _tourReadRepository.GetPublishedSummariesAsync();
    }

    // Whether a tour matches is decided by the preference, so both are loaded as aggregates.
    public async Task<List<Guid>> GetToursMatchingPreferencesAsync(Guid touristId, IReadOnlyList<Guid> tourIds)
    {
        var preference = await _preferenceRepository.GetByTouristIdAsync(touristId);
        if (preference is null || tourIds.Count == 0)
        {
            return [];
        }

        var tours = await _tourRepository.GetByIdsAsync(tourIds);
        return tours.Where(preference.Matches).Select(tour => tour.Id).ToList();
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
