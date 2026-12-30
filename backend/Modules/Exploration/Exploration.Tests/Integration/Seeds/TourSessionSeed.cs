using Exploration.Domain.Locations;
using Exploration.Domain.TourSessions;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourSessionSeed
{
    public static readonly TourSession ExplorersActiveFortressUnderground;
    public static readonly TourSession SecondExplorersActiveKnezMihailovaWithFirstKeyPointReached;
    public static readonly TourSession BuyersCompletedKalemegdan;
    public static readonly TourSession FourthExplorersCompletedZrenjanin;
    public static readonly TourSession FifthExplorersCompletedZrenjanin;
    public static readonly TourSession SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint;
    public static readonly TourSession SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint;
    public static readonly TourSession EighthExplorersZrenjaninAbandonedBeforeFirstKeyPoint;
    public static readonly TourSession FourthExplorersActiveZrenjaninWithFirstKeyPointReached;
    public static readonly TourSession FifthExplorersActiveSuboticaWithFirstKeyPointReached;
    public static readonly TourSession SixthExplorersActiveSubotica;
    public static readonly TourSession SeventhExplorersVrsacAbandonedBeforeFirstKeyPoint;
    public static readonly TourSession EighthExplorersVrsacAbandonedBeforeFirstKeyPoint;
    public static readonly TourSession FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached;
    public static readonly TourSession FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached;
    public static readonly TourSession SixthExplorersOlderCompletedAvala;
    public static readonly TourSession SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached;
    public static readonly TourSession BuyersOlderAbandonedSkadarlija;
    public static readonly TourSession BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions;

    static TourSessionSeed()
    {
        ExplorersActiveFortressUnderground = new(WellKnownUsers.Explorer,
            TourSeed.PublishedModeratelyPricedFortress.Id, new Location(45.2671, 19.8335));

        SecondExplorersActiveKnezMihailovaWithFirstKeyPointReached = new(WellKnownUsers.SecondExplorer,
            TourSeed.ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.Id, new Location(44.8164, 20.4600));
        SecondExplorersActiveKnezMihailovaWithFirstKeyPointReached.CompleteKeyPoint(
            TourSeed.ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.KeyPoints[0].Id, false);

        BuyersCompletedKalemegdan = new(TourPurchaseSeed.Buyer,
            TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id, new Location(44.8231, 20.4504));
        BuyersCompletedKalemegdan.CompleteKeyPoint(TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.KeyPoints[0].Id, false);
        BuyersCompletedKalemegdan.CompleteKeyPoint(TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.KeyPoints[1].Id, true);

        FourthExplorersCompletedZrenjanin = new(WellKnownUsers.FourthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        FourthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false);
        FourthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[1].Id, false);
        FourthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[2].Id, true);

        FifthExplorersCompletedZrenjanin = new(WellKnownUsers.FifthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        FifthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false);
        FifthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[1].Id, false);
        FifthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[2].Id, true);

        SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint = new(WellKnownUsers.SixthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false);
        SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.Abandon();

        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint = new(WellKnownUsers.SeventhExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false);
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[1].Id, false);
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.Abandon();

        EighthExplorersZrenjaninAbandonedBeforeFirstKeyPoint = new(WellKnownUsers.EighthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        EighthExplorersZrenjaninAbandonedBeforeFirstKeyPoint.Abandon();

        FourthExplorersActiveZrenjaninWithFirstKeyPointReached = new(WellKnownUsers.FourthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        FourthExplorersActiveZrenjaninWithFirstKeyPointReached.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false);

        FifthExplorersActiveSuboticaWithFirstKeyPointReached = new(WellKnownUsers.FifthExplorer,
            TourSeed.ArchivedSuboticaWithOnlyActiveSessions.Id, new Location(46.1003, 19.6656));
        FifthExplorersActiveSuboticaWithFirstKeyPointReached.CompleteKeyPoint(TourSeed.ArchivedSuboticaWithOnlyActiveSessions.KeyPoints[0].Id, false);

        SixthExplorersActiveSubotica = new(WellKnownUsers.SixthExplorer,
            TourSeed.ArchivedSuboticaWithOnlyActiveSessions.Id, new Location(46.1003, 19.6656));

        SeventhExplorersVrsacAbandonedBeforeFirstKeyPoint = new(WellKnownUsers.SeventhExplorer,
            TourSeed.ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.Id, new Location(45.1206, 21.3003));
        SeventhExplorersVrsacAbandonedBeforeFirstKeyPoint.Abandon();

        EighthExplorersVrsacAbandonedBeforeFirstKeyPoint = new(WellKnownUsers.EighthExplorer,
            TourSeed.ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.Id, new Location(45.1206, 21.3003));
        EighthExplorersVrsacAbandonedBeforeFirstKeyPoint.Abandon();

        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached = new(WellKnownUsers.FourthExplorer,
            TourSeed.PublishedMonasteries.Id, new Location(45.1185, 19.9473));
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.RecordActivity(new Location(45.1185, 19.9473));
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[0].Id, false);
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[1].Id, false);
        // Left (not active), because this tourist already has an active run of another tour and a tourist has at most one active run.
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.Abandon();

        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached = new(WellKnownUsers.FifthExplorer,
            TourSeed.PublishedLakeside.Id, new Location(46.1005, 19.7633));
        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached.RecordActivity(new Location(46.1005, 19.7633));
        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedLakeside.KeyPoints[0].Id, false);
        // Left (not active), because this tourist already has an active run of another tour and a tourist has at most one active run.
        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached.Abandon();

        SixthExplorersOlderCompletedAvala = new(WellKnownUsers.SixthExplorer,
            TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id, new Location(44.8176, 20.4600));
        SixthExplorersOlderCompletedAvala.RecordActivity(new Location(44.8176, 20.4600));
        SixthExplorersOlderCompletedAvala.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[0].Id, false);
        SixthExplorersOlderCompletedAvala.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[1].Id, false);
        SixthExplorersOlderCompletedAvala.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[2].Id, true);

        // The latest run must start strictly after the older one, so the order by StartedAt is certain.
        Thread.Sleep(10);
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached = new(WellKnownUsers.SixthExplorer,
            TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id, new Location(44.8176, 20.4600));
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached.RecordActivity(new Location(44.8176, 20.4600));
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[0].Id, false);
        // Left (not active), because this tourist already has an active run of another tour and a tourist has at most one active run.
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached.Abandon();

        BuyersOlderAbandonedSkadarlija = new(TourPurchaseSeed.Buyer,
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, new Location(44.8150, 20.4600));
        BuyersOlderAbandonedSkadarlija.Abandon();

        // The latest run must start strictly after the older one, so the order by StartedAt is certain.
        Thread.Sleep(10);
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions = new(TourPurchaseSeed.Buyer,
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, new Location(44.8150, 20.4600));
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.RecordActivity(new Location(44.8150, 20.4600));
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.CompleteKeyPoint(
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.KeyPoints[0].Id, false);
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.RecordActivity(new Location(44.8200, 20.4500));
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.Abandon();
    }

    public static TourSession[] All =>
    [
        ExplorersActiveFortressUnderground, SecondExplorersActiveKnezMihailovaWithFirstKeyPointReached, BuyersCompletedKalemegdan,
        FourthExplorersCompletedZrenjanin, FifthExplorersCompletedZrenjanin, SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint,
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint, EighthExplorersZrenjaninAbandonedBeforeFirstKeyPoint,
        FourthExplorersActiveZrenjaninWithFirstKeyPointReached, FifthExplorersActiveSuboticaWithFirstKeyPointReached,
        SixthExplorersActiveSubotica, SeventhExplorersVrsacAbandonedBeforeFirstKeyPoint, EighthExplorersVrsacAbandonedBeforeFirstKeyPoint,
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached, FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached,
        SixthExplorersOlderCompletedAvala, SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached,
        BuyersOlderAbandonedSkadarlija, BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions
    ];
}
