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
    // The gallery is in the wealthy buyer's cart, so buying the cart buys a refunded tour again.
    public static readonly TourPurchaseToken WealthyBuyersRefundedGallery = new(WalletSeed.WealthyBuyer, ProductSeed.CheapGallery.EntityId, ProductSeed.CheapGallery.Name, ProductSeed.CheapGallery.Price);
    public static readonly TourPurchaseToken ThirdExplorersSkadarlijaPaidPartlyWithGiftCard = TourPurchaseToken.PaidWithGiftCard(WellKnownUsers.ThirdExplorer, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Name, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Price, GiftCardSeed.SecondExplorerToThirdExplorer.Amount);
    public static readonly TourPurchaseToken ThirdExplorersStartedKalemegdan = new(WellKnownUsers.ThirdExplorer, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Name, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Price);

    static TourPurchaseTokenSeed()
    {
        ThirdExplorersRefundedMountain.Refund(false, DateTime.UtcNow);
        WealthyBuyersRefundedGallery.Refund(false, DateTime.UtcNow);
    }

    public static TourPurchaseToken[] All => [WealthyBuyersKalemegdan, WealthyBuyersSkadarlija, BuyerOfArchivedToursAvala, ThirdExplorersRefundedMountain, WealthyBuyersRefundedGallery, ThirdExplorersSkadarlijaPaidPartlyWithGiftCard, ThirdExplorersStartedKalemegdan];
}
