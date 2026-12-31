namespace Exploration.Contracts;

public interface IExplorationApi
{
    Task<PublishedTourSummary?> GetPublishedTourAsync(Guid tourId);
    Task<List<PublishedTourSummary>> GetPublishedToursByAuthorAsync(Guid authorId);

    // Of the given tours, those the tourist has started: a tour counts as started once the tourist
    // has a session of it, whether that session is active, abandoned or completed.
    Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds);

    // Every published tour, by name. Payment recommends from them the tours that fit a tourist's budget.
    Task<List<PublishedTourSummary>> GetPublishedToursAsync();

    // Of the given tours, those that match the tourist's tour preferences: every kind of criterion the
    // tourist filled in (difficulty, transport mode, tags) must match at least one of its values, as the
    // tour search combines its filters. Unlike the search, tags match without regard to case, as
    // everywhere else in tour preferences. None when the tourist has no preferences.
    Task<List<Guid>> GetToursMatchingPreferencesAsync(Guid touristId, IReadOnlyList<Guid> tourIds);

    // Every tour the author made, whatever its status, so that a tour sold and later archived is
    // still there, with its duration: its shortest transport time, or none without transport times.
    Task<List<TourDuration>> GetTourDurationsByAuthorAsync(Guid authorId);
}
