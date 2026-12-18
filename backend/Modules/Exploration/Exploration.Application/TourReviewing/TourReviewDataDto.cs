namespace Exploration.Application.TourReviewing;

public sealed record TourReviewDataDto(int Rating, string Comment, List<string> ImageUrls);
