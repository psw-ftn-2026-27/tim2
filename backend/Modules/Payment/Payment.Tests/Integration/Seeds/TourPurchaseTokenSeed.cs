using Exploration.Tests.Integration.Seeds;
using Payment.Application.Discounts;
using Payment.Domain.Coupons;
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
    public static readonly TourPurchaseToken ThirdExplorersFortressWithCoupon = TourPurchaseToken.FromCart(WellKnownUsers.ThirdExplorer, TourSeed.PublishedModeratelyPricedFortress.Id, TourSeed.PublishedModeratelyPricedFortress.Name, TourSeed.PublishedModeratelyPricedFortress.Price, 0, true, new CouponDiscount(CouponSeed.SecondExplorerAllToursCoupon.Code, TourSeed.PublishedModeratelyPricedFortress.Id, TourSeed.PublishedModeratelyPricedFortress.Name, 180));

    // Purchases of the second explorer's tours around a day twenty days ago, far from every other
    // purchase, for the edges of a sales analytics day: one half an hour before the day ends, one at
    // the midnight after it, and one made three days before it and refunded on it. Their buyer has no
    // wallet or cart, so no other test sees them.
    public static readonly Guid BuyerAroundAnalyticsDay = Guid.Parse("7a1e5000-0000-0000-0000-000000000001");
    public static readonly DateOnly AnalyticsDay = DiscountCalendar.Today().AddDays(-20);
    public static readonly TourPurchaseToken LakesideLateOnAnalyticsDay = new(BuyerAroundAnalyticsDay, TourSeed.PublishedLakeside.Id, TourSeed.PublishedLakeside.Name, TourSeed.PublishedLakeside.Price, AnalyticsDay.ToDateTime(new TimeOnly(23, 30), DateTimeKind.Utc));
    public static readonly TourPurchaseToken SynagogueAtMidnightAfterAnalyticsDay = new(BuyerAroundAnalyticsDay, TourSeed.PublishedSynagogueWithSecretOnVisibleKeyPoint.Id, TourSeed.PublishedSynagogueWithSecretOnVisibleKeyPoint.Name, TourSeed.PublishedSynagogueWithSecretOnVisibleKeyPoint.Price, AnalyticsDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    public static readonly TourPurchaseToken FortressBoughtBeforeAndRefundedOnAnalyticsDay = new(BuyerAroundAnalyticsDay, TourSeed.PublishedModeratelyPricedFortress.Id, TourSeed.PublishedModeratelyPricedFortress.Name, TourSeed.PublishedModeratelyPricedFortress.Price, AnalyticsDay.AddDays(-3).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));

    // Purchases that make two tours candidates for budget recommendations: the Mountain, on an active
    // 25% discount, and the archived Castle, which may not be recommended. Forty days ago, far from every
    // other purchase; their buyer has no wallet or cart, so no other test sees them.
    public static readonly Guid BuyerOfRecommendationCandidates = Guid.Parse("7a1e5000-0000-0000-0000-000000000002");
    public static readonly TourPurchaseToken DiscountedMountainOfAnotherBuyer = new(BuyerOfRecommendationCandidates, TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.Name, TourSeed.PublishedExpensiveMountain.Price, Noon(-40));
    public static readonly TourPurchaseToken ArchivedCastleOfAnotherBuyer = new(BuyerOfRecommendationCandidates, TourSeed.ArchivedCastle.Id, TourSeed.ArchivedCastle.Name, TourSeed.ArchivedCastle.Price, Noon(-40));

    static TourPurchaseTokenSeed()
    {
        ThirdExplorersRefundedMountain.Refund(false, DateTime.UtcNow);
        WealthyBuyersRefundedGallery.Refund(false, DateTime.UtcNow);
        FortressBoughtBeforeAndRefundedOnAnalyticsDay.Refund(false, AnalyticsDay.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));
    }

    public static TourPurchaseToken[] All => [WealthyBuyersKalemegdan, WealthyBuyersSkadarlija, BuyerOfArchivedToursAvala, ThirdExplorersRefundedMountain, WealthyBuyersRefundedGallery, ThirdExplorersSkadarlijaPaidPartlyWithGiftCard, ThirdExplorersStartedKalemegdan, WealthyBuyersBridgesDuringEndedDiscount, ArchivedTourBuyersBridgesBeforeEndedDiscount, SecondExplorersBridgesLongBeforeEndedDiscount, LakesideLateOnAnalyticsDay, SynagogueAtMidnightAfterAnalyticsDay, FortressBoughtBeforeAndRefundedOnAnalyticsDay, ThirdExplorersFortressWithCoupon, DiscountedMountainOfAnotherBuyer, ArchivedCastleOfAnotherBuyer];

    private static DateTime Noon(int daysFromToday)
    {
        return DiscountCalendar.Today().AddDays(daysFromToday).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
    }
}
