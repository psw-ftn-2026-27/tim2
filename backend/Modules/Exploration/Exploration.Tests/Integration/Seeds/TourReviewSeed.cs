using Exploration.Domain.TourReviews;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourReviewSeed
{
    public static readonly TourReview FifthExplorersLakesideWithOneImage = new(TourSeed.PublishedLakeside.Id, WellKnownUsers.FifthExplorer,
        new ReviewContent(3, "Lepa staza, ali je drugi deo obale bio zatvoren.", [new ReviewImage("/images/recenzija-palic.jpg")]), 50);
    public static readonly TourReview SeventhExplorersLakesideWithoutImages = new(TourSeed.PublishedLakeside.Id, WellKnownUsers.SeventhExplorer,
        new ReviewContent(5, "Najlepša šetnja oko jezera.", []), 100);

    public static TourReview[] All => [FifthExplorersLakesideWithOneImage, SeventhExplorersLakesideWithoutImages];
}
