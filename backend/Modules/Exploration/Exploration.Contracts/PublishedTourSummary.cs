namespace Exploration.Contracts;

// PublishedAt is the moment (UTC) since which the tour has been offered at its price.
public sealed record PublishedTourSummary(Guid TourId, string Name, Guid AuthorId, int Price, DateTime PublishedAt);
