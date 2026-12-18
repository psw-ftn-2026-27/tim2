namespace Exploration.Application.TourBrowsing;

// Without a choice the newest reviews come first; any direction other than ascending sorts descending.
public sealed record TourReviewSortDto(
    TourReviewSortField SortBy = TourReviewSortField.CreatedAt,
    SortDirection Direction = SortDirection.Descending);
