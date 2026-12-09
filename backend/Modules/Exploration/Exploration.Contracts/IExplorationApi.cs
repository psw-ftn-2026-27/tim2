namespace Exploration.Contracts;

public interface IExplorationApi
{
    Task<PublishedTourSummary?> GetPublishedTourAsync(Guid tourId);
    Task<List<PublishedTourSummary>> GetPublishedToursByAuthorAsync(Guid authorId);

    // Of the given tours, those the tourist has started: a tour counts as started once the tourist
    // has a session of it, whether that session is active, abandoned or completed.
    Task<List<Guid>> GetStartedTourIdsAsync(Guid touristId, IReadOnlyList<Guid> tourIds);
}
