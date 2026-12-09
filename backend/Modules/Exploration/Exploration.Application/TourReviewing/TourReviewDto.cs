namespace Exploration.Application.TourReviewing;

public sealed record TourReviewDto(
    Guid Id,
    int Rating,
    string Comment,
    List<string> ImageUrls,
    DateTime CreatedAt,
    DateTime? LastModifiedAt,
    double CompletionPercentage);
