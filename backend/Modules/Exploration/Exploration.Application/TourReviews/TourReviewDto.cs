namespace Exploration.Application.TourReviews;

public sealed record TourReviewDto(
    Guid Id,
    int Rating,
    string Comment,
    List<string> ImageUrls,
    DateTime CreatedAt,
    DateTime? LastModifiedAt,
    double CompletionPercentage,
    int ReviewNumber);
