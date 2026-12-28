namespace Exploration.Contracts;

// PublishedAt is the moment (UTC) the tour was published for the first time. Reactivating an archived
// tour does not change it, so the tour was not necessarily offered on every day since.
public sealed record PublishedTourSummary(Guid TourId, string Name, Guid AuthorId, int Price, DateTime PublishedAt);
