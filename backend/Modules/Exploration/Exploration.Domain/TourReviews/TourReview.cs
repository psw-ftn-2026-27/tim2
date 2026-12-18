using Shared.Domain;

namespace Exploration.Domain.TourReviews;

public sealed class TourReview : AggregateRoot
{
    private readonly List<ReviewImage> _images = [];

    public Guid TourId { get; private set; }
    public Guid TouristId { get; private set; }
    public int Rating { get; private set; }
    public string Comment { get; private set; }
    public IReadOnlyList<ReviewImage> Images => _images;
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastModifiedAt { get; private set; }
    public double CompletionPercentage { get; private set; }

    private TourReview()
    {
        Comment = null!;
    }

    // The content arrives already valid (P6), because ReviewContent checks it when it is created. The current
    // time is a parameter, so the creation time can be tested.
    public TourReview(Guid tourId, Guid touristId, ReviewContent content, double completionPercentage, DateTime now)
        : base(Guid.NewGuid())
    {
        TourId = tourId;
        TouristId = touristId;
        Rating = content.Rating;
        Comment = content.Comment;
        _images.AddRange(content.Images);
        CreatedAt = now;
        CompletionPercentage = completionPercentage;
    }

    // Only the rating, the comment and the images change; the creation time and the percentage stay (P9).
    public void Edit(ReviewContent content, DateTime now)
    {
        Rating = content.Rating;
        Comment = content.Comment;
        _images.Clear();
        _images.AddRange(content.Images);
        LastModifiedAt = now;
    }
}
