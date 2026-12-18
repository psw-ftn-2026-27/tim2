namespace Exploration.Domain.TourReviews;

public sealed record ReviewImage
{
    public string Url { get; private init; }

    private ReviewImage()
    {
        Url = null!;
    }

    public ReviewImage(string url)
    {
        Url = url;
    }
}
