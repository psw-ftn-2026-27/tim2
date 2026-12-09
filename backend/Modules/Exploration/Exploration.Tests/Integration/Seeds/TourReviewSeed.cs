using Exploration.Domain.TourReviews;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourReviewSeed
{
    public static readonly TourReview FifthExplorersLakesideWithOneImage = new(TourSeed.PublishedLakeside.Id, WellKnownUsers.FifthExplorer,
        new ReviewContent(3, "Lepa staza, ali je drugi deo obale bio zatvoren.", [new ReviewImage("/images/recenzija-palic.jpg")]), 50,
        new DateTime(2026, 4, 12, 9, 0, 0, DateTimeKind.Utc));
    public static readonly TourReview SeventhExplorersLakesideWithoutImages = new(TourSeed.PublishedLakeside.Id, WellKnownUsers.SeventhExplorer,
        new ReviewContent(5, "Najlepša šetnja oko jezera.", []), 100,
        new DateTime(2026, 4, 20, 17, 30, 0, DateTimeKind.Utc));

    // The vineyard reviews differ in rating and in creation time, and neither order follows the other, so every
    // sort gives its own order; nobody rated the tour 1 or 3.
    public static readonly TourReview EighthExplorersVineyardsRatedTwoInMarch = new(TourSeed.PublishedVineyards.Id, WellKnownUsers.EighthExplorer,
        new ReviewContent(2, "Vino odlično, ali je staza bila blatnjava.", []), 60,
        new DateTime(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc));
    public static readonly TourReview SecondExplorersVineyardsRatedFiveInJanuary = new(TourSeed.PublishedVineyards.Id, WellKnownUsers.SecondExplorer,
        new ReviewContent(5, "Pogled sa vinograda je nezaboravan.", [new ReviewImage("/images/recenzija-vinogradi.jpg")]), 100,
        new DateTime(2026, 1, 15, 14, 0, 0, DateTimeKind.Utc));
    public static readonly TourReview ThirdExplorersVineyardsRatedFourInFebruary = new(TourSeed.PublishedVineyards.Id, WellKnownUsers.ThirdExplorer,
        new ReviewContent(4, "Lepa tura, vredi je proći peške.", []), 80,
        new DateTime(2026, 2, 10, 8, 0, 0, DateTimeKind.Utc));

    public static TourReview[] All =>
    [
        FifthExplorersLakesideWithOneImage, SeventhExplorersLakesideWithoutImages,
        EighthExplorersVineyardsRatedTwoInMarch, SecondExplorersVineyardsRatedFiveInJanuary, ThirdExplorersVineyardsRatedFourInFebruary
    ];
}
