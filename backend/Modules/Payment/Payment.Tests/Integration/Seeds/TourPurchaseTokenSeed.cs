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

    // Purchases of the Bridges tour around its discount, which applied from three days ago until
    // yesterday: one in those days, one in the three days before them, one earlier than both. A buyer
    // owns a tour once, so each is by a different buyer.
    public static readonly TourPurchaseToken WealthyBuyersBridgesDuringEndedDiscount = new(WalletSeed.WealthyBuyer, TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Name, TourSeed.PublishedBridgesWithTwoKeyPoints.Price, Noon(-2));
    public static readonly TourPurchaseToken ArchivedTourBuyersBridgesBeforeEndedDiscount = new(WalletSeed.BuyerOfArchivedTour, TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Name, TourSeed.PublishedBridgesWithTwoKeyPoints.Price, Noon(-5));
    public static readonly TourPurchaseToken SecondExplorersBridgesLongBeforeEndedDiscount = new(WellKnownUsers.SecondExplorer, TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Name, TourSeed.PublishedBridgesWithTwoKeyPoints.Price, Noon(-7));

    // Bought with the 15% coupon of the Fortress author: 15% of 1200 EC.
    public static readonly TourPurchaseToken ThirdExplorersFortressWithCoupon = new(WellKnownUsers.ThirdExplorer, TourSeed.PublishedModeratelyPricedFortress.Id, TourSeed.PublishedModeratelyPricedFortress.Name, TourSeed.PublishedModeratelyPricedFortress.Price, CouponSeed.SecondExplorerAllToursCoupon.Code, 180);

    public static TourPurchaseToken[] All => [WealthyBuyersKalemegdan, WealthyBuyersSkadarlija, BuyerOfArchivedToursAvala, WealthyBuyersBridgesDuringEndedDiscount, ArchivedTourBuyersBridgesBeforeEndedDiscount, SecondExplorersBridgesLongBeforeEndedDiscount, ThirdExplorersFortressWithCoupon];

    private static DateTime Noon(int daysFromToday)
    {
        return DiscountCalendar.Today().AddDays(daysFromToday).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
    }
}
