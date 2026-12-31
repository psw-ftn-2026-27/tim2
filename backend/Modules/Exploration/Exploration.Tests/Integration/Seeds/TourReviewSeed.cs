using Exploration.Domain.TourReviews;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourReviewSeed
{
    // A review is written after its tour is published, so every review is dated a few milliseconds after the
    // publishing of its tour: in the same month, and in a fixed order that the sorting tests rely on.
    public static readonly TourReview FifthExplorersLakesideWithOneImage = new(TourSeed.PublishedLakeside.Id, WellKnownUsers.FifthExplorer,
        new ReviewContent(3, "Lepa staza, ali je drugi deo obale bio zatvoren.", [new ReviewImage("/images/recenzija-palic.jpg")]), 50,
        TourSeed.PublishedLakeside.PublishedAt!.Value.AddMilliseconds(1));
    public static readonly TourReview SeventhExplorersLakesideWithoutImages = new(TourSeed.PublishedLakeside.Id, WellKnownUsers.SeventhExplorer,
        new ReviewContent(5, "Najlepša šetnja oko jezera.", []), 100,
        TourSeed.PublishedLakeside.PublishedAt!.Value.AddMilliseconds(2));

    // The vineyard reviews differ in rating and in creation time, and neither order follows the other, so every
    // sort gives its own order; nobody rated the tour 1 or 3.
    public static readonly TourReview EighthExplorersVineyardsRatedTwoWrittenThird = new(TourSeed.PublishedVineyards.Id, WellKnownUsers.EighthExplorer,
        new ReviewContent(2, "Vino odlično, ali je staza bila blatnjava.", []), 60,
        TourSeed.PublishedVineyards.PublishedAt!.Value.AddMilliseconds(3));
    public static readonly TourReview SecondExplorersVineyardsRatedFiveWrittenFirst = new(TourSeed.PublishedVineyards.Id, WellKnownUsers.SecondExplorer,
        new ReviewContent(5, "Pogled sa vinograda je nezaboravan.", [new ReviewImage("/images/recenzija-vinogradi.jpg")]), 100,
        TourSeed.PublishedVineyards.PublishedAt!.Value.AddMilliseconds(1));
    public static readonly TourReview ThirdExplorersVineyardsRatedFourWrittenSecond = new(TourSeed.PublishedVineyards.Id, WellKnownUsers.ThirdExplorer,
        new ReviewContent(4, "Lepa tura, vredi je proći peške.", []), 80,
        TourSeed.PublishedVineyards.PublishedAt!.Value.AddMilliseconds(2));

    public static readonly TourReview EighthExplorersArchivedCastle = new(TourSeed.ArchivedCastle.Id, WellKnownUsers.EighthExplorer,
        new ReviewContent(4, "Dvorac je lep, ali je kapela bila zaključana.", []), 100,
        TourSeed.ArchivedCastle.PublishedAt!.Value.AddMilliseconds(1));

    public static TourReview[] All =>
    [
        FifthExplorersLakesideWithOneImage, SeventhExplorersLakesideWithoutImages,
        EighthExplorersVineyardsRatedTwoWrittenThird, SecondExplorersVineyardsRatedFiveWrittenFirst, ThirdExplorersVineyardsRatedFourWrittenSecond,
        EighthExplorersArchivedCastle
    ];
}
