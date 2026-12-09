using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourReviews;

// What the tourist writes in a review: the rating, the comment and the images. They are always given
// together, so a valid rating (P6) and a non-empty comment are checked once, here.
public sealed record ReviewContent
{
    private const int MinRating = 1;
    private const int MaxRating = 5;

    public int Rating { get; private init; }
    public string Comment { get; private init; }
    public IReadOnlyList<ReviewImage> Images { get; private init; }

    public ReviewContent(int rating, string comment, List<ReviewImage> images)
    {
        if (rating < MinRating || rating > MaxRating)
        {
            throw new DomainException($"The rating must be a whole number from {MinRating} to {MaxRating}.");
        }
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("The review requires a comment.");
        }

        Rating = rating;
        Comment = comment;
        Images = images;
    }
}
