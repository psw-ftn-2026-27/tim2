using Exploration.Tests.Integration.Seeds;
using Payment.Application.Discounts;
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

    // Purchases of the Bridges tour around its discount, which applied from three days ago until
    // yesterday: one in those days, one in the three days before them, one earlier than both. A buyer
    // owns a tour once, so each is by a different buyer.
    public static readonly TourPurchaseToken WealthyBuyersBridgesDuringEndedDiscount = new(WalletSeed.WealthyBuyer, TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Name, TourSeed.PublishedBridgesWithTwoKeyPoints.Price, Noon(-2));
    public static readonly TourPurchaseToken ArchivedTourBuyersBridgesBeforeEndedDiscount = new(WalletSeed.BuyerOfArchivedTour, TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Name, TourSeed.PublishedBridgesWithTwoKeyPoints.Price, Noon(-5));
    public static readonly TourPurchaseToken SecondExplorersBridgesLongBeforeEndedDiscount = new(WellKnownUsers.SecondExplorer, TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Name, TourSeed.PublishedBridgesWithTwoKeyPoints.Price, Noon(-7));

    // Bought with the 15% coupon of the Fortress author: 15% of 1200 EC. A coupon purchase cannot be refunded.
    public static readonly TourPurchaseToken ThirdExplorersFortressWithCoupon = TourPurchaseToken.FromCart(WellKnownUsers.ThirdExplorer, TourSeed.PublishedModeratelyPricedFortress.Id, TourSeed.PublishedModeratelyPricedFortress.Name, TourSeed.PublishedModeratelyPricedFortress.Price, 0, true, CouponSeed.SecondExplorerAllToursCoupon.Code, 180);

    static TourPurchaseTokenSeed()
    {
        ThirdExplorersRefundedMountain.Refund(false, DateTime.UtcNow);
        WealthyBuyersRefundedGallery.Refund(false, DateTime.UtcNow);
    }

    public static TourPurchaseToken[] All => [WealthyBuyersKalemegdan, WealthyBuyersSkadarlija, BuyerOfArchivedToursAvala, ThirdExplorersRefundedMountain, WealthyBuyersRefundedGallery, ThirdExplorersSkadarlijaPaidPartlyWithGiftCard, ThirdExplorersStartedKalemegdan, WealthyBuyersBridgesDuringEndedDiscount, ArchivedTourBuyersBridgesBeforeEndedDiscount, SecondExplorersBridgesLongBeforeEndedDiscount, ThirdExplorersFortressWithCoupon];

    private static DateTime Noon(int daysFromToday)
    {
        return DiscountCalendar.Today().AddDays(daysFromToday).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
    }
}
