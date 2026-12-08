using Exploration.Tests.Integration.Seeds;
using Payment.Domain.TourPurchaseTokens;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class TourPurchaseTokenSeed
{
    public static readonly TourPurchaseToken WealthyBuyersKalemegdan = new(WalletSeed.WealthyBuyer, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Name, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Price);
    public static readonly TourPurchaseToken WealthyBuyersSkadarlija = new(WalletSeed.WealthyBuyer, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Name, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Price);
    public static readonly TourPurchaseToken BuyerOfArchivedToursAvala = new(WalletSeed.BuyerOfArchivedTour, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Name, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Price);
    public static readonly TourPurchaseToken ThirdExplorersRefundedMountain = new(WellKnownUsers.ThirdExplorer, TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.Name, TourSeed.PublishedExpensiveMountain.Price);
    public static readonly TourPurchaseToken ThirdExplorersStartedKalemegdan = new(WellKnownUsers.ThirdExplorer, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Name, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Price);

    static TourPurchaseTokenSeed()
    {
        ThirdExplorersRefundedMountain.Refund(false, DateTime.UtcNow);
    }

    public static TourPurchaseToken[] All => [WealthyBuyersKalemegdan, WealthyBuyersSkadarlija, BuyerOfArchivedToursAvala, ThirdExplorersRefundedMountain, ThirdExplorersStartedKalemegdan];
}
