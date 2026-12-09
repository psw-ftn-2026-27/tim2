namespace Exploration.Contracts;

public interface IExplorationApi
{
    Task<PublishedTourSummary?> GetPublishedTourAsync(Guid tourId);
    Task<List<PublishedTourSummary>> GetPublishedToursByAuthorAsync(Guid authorId);

    // Of the given tours, those the tourist has started: a tour counts as started once the tourist
    // has a session of it, whether that session is active, abandoned or completed.
    Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds);

    // The duration of each of the given tours, whatever its status, so that a tour sold and later
    // archived still has one. A tour is as long as its shortest transport time; a tour without
    // transport times, or one that does not exist, is left out.
    Task<List<TourDuration>> GetTourDurationsAsync(IReadOnlyList<Guid> tourIds);
}
