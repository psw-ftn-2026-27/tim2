namespace Exploration.Contracts;

public interface IExplorationApi
{
    Task<PublishedTourSummary?> GetPublishedTourAsync(Guid tourId);
    Task<List<PublishedTourSummary>> GetPublishedToursByAuthorAsync(Guid authorId);

    // Of the given tours, those the tourist has started: a tour counts as started once the tourist
    // has a session of it, whether that session is active, abandoned or completed.
    Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds);

    // Every tour the author made, whatever its status, so that a tour sold and later archived is
    // still there, with its duration: its shortest transport time, or none without transport times.
    Task<List<TourDuration>> GetTourDurationsByAuthorAsync(Guid authorId);
}
