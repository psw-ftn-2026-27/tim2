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
    public static readonly TourSession EighthExplorersCompletedVineyards;
    public static readonly TourSession EighthExplorersCompletedMonasteries;
    public static readonly TourSession EighthExplorersCompletedCastle;
    public static readonly TourSession EighthExplorersCompletedBridges;
    public static readonly TourSession EighthExplorersActiveLakesideWithTwoRecordedPositions;

    static TourSessionSeed()
    {
        ExplorersActiveFortressUnderground = new(WellKnownUsers.Explorer,
            TourSeed.PublishedModeratelyPricedFortress.Id, new Location(45.2671, 19.8335));

        SecondExplorersActiveKnezMihailovaWithFirstKeyPointReached = new(WellKnownUsers.SecondExplorer,
            TourSeed.ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.Id, new Location(44.8164, 20.4600));
        SecondExplorersActiveKnezMihailovaWithFirstKeyPointReached.CompleteKeyPoint(
            TourSeed.ArchivedKnezMihailovaWithSecondKeyPointAtSecondExplorersPosition.KeyPoints[0].Id, false, DateTime.UtcNow);

        BuyersCompletedKalemegdan = new(TourPurchaseSeed.Buyer,
            TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id, new Location(44.8231, 20.4504));
        BuyersCompletedKalemegdan.CompleteKeyPoint(TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.KeyPoints[0].Id, false, DateTime.UtcNow);
        BuyersCompletedKalemegdan.CompleteKeyPoint(TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.KeyPoints[1].Id, true, DateTime.UtcNow);

        // The Zrenjanin runs check at set minutes after their start, so the durations kept at their key points
        // differ from the times between arrivals.
        FourthExplorersCompletedZrenjanin = new(WellKnownUsers.FourthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        FourthExplorersCompletedZrenjanin.RecordActivity(new Location(45.3816, 20.3906), FourthExplorersCompletedZrenjanin.StartedAt.AddMinutes(2));
        FourthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false, FourthExplorersCompletedZrenjanin.StartedAt.AddMinutes(2));
        FourthExplorersCompletedZrenjanin.RecordActivity(new Location(45.3797, 20.3885), FourthExplorersCompletedZrenjanin.StartedAt.AddMinutes(5));
        FourthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[1].Id, false, FourthExplorersCompletedZrenjanin.StartedAt.AddMinutes(5));
        FourthExplorersCompletedZrenjanin.RecordActivity(new Location(45.3809, 20.3866), FourthExplorersCompletedZrenjanin.StartedAt.AddMinutes(6));
        FourthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[2].Id, true, FourthExplorersCompletedZrenjanin.StartedAt.AddMinutes(6));

        FifthExplorersCompletedZrenjanin = new(WellKnownUsers.FifthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        FifthExplorersCompletedZrenjanin.RecordActivity(new Location(45.3816, 20.3906), FifthExplorersCompletedZrenjanin.StartedAt.AddMinutes(1));
        FifthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false, FifthExplorersCompletedZrenjanin.StartedAt.AddMinutes(1));
        FifthExplorersCompletedZrenjanin.RecordActivity(new Location(45.3797, 20.3885), FifthExplorersCompletedZrenjanin.StartedAt.AddMinutes(4));
        FifthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[1].Id, false, FifthExplorersCompletedZrenjanin.StartedAt.AddMinutes(4));
        FifthExplorersCompletedZrenjanin.RecordActivity(new Location(45.3809, 20.3866), FifthExplorersCompletedZrenjanin.StartedAt.AddMinutes(9));
        FifthExplorersCompletedZrenjanin.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[2].Id, true, FifthExplorersCompletedZrenjanin.StartedAt.AddMinutes(9));

        SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint = new(WellKnownUsers.SixthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.RecordActivity(new Location(45.3816, 20.3906), SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.StartedAt.AddMinutes(3));
        SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false, SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.StartedAt.AddMinutes(3));
        SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.Abandon(SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.StartedAt.AddMinutes(4));

        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint = new(WellKnownUsers.SeventhExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.RecordActivity(new Location(45.3816, 20.3906), SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.StartedAt.AddMinutes(2));
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false, SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.StartedAt.AddMinutes(2));
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.RecordActivity(new Location(45.3797, 20.3885), SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.StartedAt.AddMinutes(3));
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[1].Id, false, SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.StartedAt.AddMinutes(3));
        SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.Abandon(SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.StartedAt.AddMinutes(5));

        EighthExplorersZrenjaninAbandonedBeforeFirstKeyPoint = new(WellKnownUsers.EighthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        EighthExplorersZrenjaninAbandonedBeforeFirstKeyPoint.Abandon(DateTime.UtcNow);

        FourthExplorersActiveZrenjaninWithFirstKeyPointReached = new(WellKnownUsers.FourthExplorer,
            TourSeed.ArchivedZrenjaninWithMixedSessions.Id, new Location(45.3816, 20.3906));
        FourthExplorersActiveZrenjaninWithFirstKeyPointReached.CompleteKeyPoint(TourSeed.ArchivedZrenjaninWithMixedSessions.KeyPoints[0].Id, false, DateTime.UtcNow);

        FifthExplorersActiveSuboticaWithFirstKeyPointReached = new(WellKnownUsers.FifthExplorer,
            TourSeed.ArchivedSuboticaWithOnlyActiveSessions.Id, new Location(46.1003, 19.6656));
        FifthExplorersActiveSuboticaWithFirstKeyPointReached.CompleteKeyPoint(TourSeed.ArchivedSuboticaWithOnlyActiveSessions.KeyPoints[0].Id, false, DateTime.UtcNow);

        SixthExplorersActiveSubotica = new(WellKnownUsers.SixthExplorer,
            TourSeed.ArchivedSuboticaWithOnlyActiveSessions.Id, new Location(46.1003, 19.6656));

        SeventhExplorersVrsacAbandonedBeforeFirstKeyPoint = new(WellKnownUsers.SeventhExplorer,
            TourSeed.ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.Id, new Location(45.1206, 21.3003));
        SeventhExplorersVrsacAbandonedBeforeFirstKeyPoint.Abandon(DateTime.UtcNow);

        EighthExplorersVrsacAbandonedBeforeFirstKeyPoint = new(WellKnownUsers.EighthExplorer,
            TourSeed.ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint.Id, new Location(45.1206, 21.3003));
        EighthExplorersVrsacAbandonedBeforeFirstKeyPoint.Abandon(DateTime.UtcNow);

        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached = new(WellKnownUsers.FourthExplorer,
            TourSeed.PublishedMonasteries.Id, new Location(45.1185, 19.9473));
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.RecordActivity(new Location(45.1185, 19.9473), DateTime.UtcNow);
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[0].Id, false, DateTime.UtcNow);
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[1].Id, false, DateTime.UtcNow);
        // Left (not active), because this tourist already has an active run of another tour and a tourist has at most one active run.
        FourthExplorersRecentlyActiveMonasteriesWithTwoOfThreeKeyPointsReached.Abandon(DateTime.UtcNow);

        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached = new(WellKnownUsers.FifthExplorer,
            TourSeed.PublishedLakeside.Id, new Location(46.1005, 19.7633));
        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached.RecordActivity(new Location(46.1005, 19.7633), DateTime.UtcNow);
        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedLakeside.KeyPoints[0].Id, false, DateTime.UtcNow);
        // Left (not active), because this tourist already has an active run of another tour and a tourist has at most one active run.
        FifthExplorersRecentlyActiveLakesideWithOneOfTwoKeyPointsReached.Abandon(DateTime.UtcNow);

        SixthExplorersOlderCompletedAvala = new(WellKnownUsers.SixthExplorer,
            TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id, new Location(44.8176, 20.4600));
        SixthExplorersOlderCompletedAvala.RecordActivity(new Location(44.8176, 20.4600), DateTime.UtcNow);
        SixthExplorersOlderCompletedAvala.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[0].Id, false, DateTime.UtcNow);
        SixthExplorersOlderCompletedAvala.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[1].Id, false, DateTime.UtcNow);
        SixthExplorersOlderCompletedAvala.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[2].Id, true, DateTime.UtcNow);

        // The latest run must start strictly after the older one, so the order by StartedAt is certain.
        Thread.Sleep(10);
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached = new(WellKnownUsers.SixthExplorer,
            TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id, new Location(44.8176, 20.4600));
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached.RecordActivity(new Location(44.8176, 20.4600), DateTime.UtcNow);
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached.CompleteKeyPoint(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.KeyPoints[0].Id, false, DateTime.UtcNow);
        // Left (not active), because this tourist already has an active run of another tour and a tourist has at most one active run.
        SixthExplorersLatestRecentlyActiveAvalaWithOneOfThreeKeyPointsReached.Abandon(DateTime.UtcNow);

        BuyersOlderAbandonedSkadarlija = new(TourPurchaseSeed.Buyer,
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, new Location(44.8150, 20.4600));
        BuyersOlderAbandonedSkadarlija.Abandon(DateTime.UtcNow);

        // The latest run must start strictly after the older one, so the order by StartedAt is certain.
        Thread.Sleep(10);
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions = new(TourPurchaseSeed.Buyer,
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, new Location(44.8150, 20.4600));
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.RecordActivity(new Location(44.8150, 20.4600), DateTime.UtcNow);
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.CompleteKeyPoint(
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.KeyPoints[0].Id, false, DateTime.UtcNow);
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.RecordActivity(new Location(44.8200, 20.4500), DateTime.UtcNow);
        BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions.Abandon(DateTime.UtcNow);

        // The eighth explorer's runs feed the tourist's own statistics: completed runs of tours with tags that tie,
        // next to an active run and the abandoned runs above, whose tags must not count.
        EighthExplorersCompletedVineyards = new(WellKnownUsers.EighthExplorer, TourSeed.PublishedVineyards.Id, new Location(45.2027, 19.9342));
        EighthExplorersCompletedVineyards.RecordActivity(new Location(45.2027, 19.9342), EighthExplorersCompletedVineyards.StartedAt.AddMinutes(2));
        EighthExplorersCompletedVineyards.CompleteKeyPoint(TourSeed.PublishedVineyards.KeyPoints[0].Id, false, EighthExplorersCompletedVineyards.StartedAt.AddMinutes(2));
        EighthExplorersCompletedVineyards.RecordActivity(new Location(45.1986, 19.9301), EighthExplorersCompletedVineyards.StartedAt.AddMinutes(5));
        EighthExplorersCompletedVineyards.CompleteKeyPoint(TourSeed.PublishedVineyards.KeyPoints[1].Id, true, EighthExplorersCompletedVineyards.StartedAt.AddMinutes(5));

        EighthExplorersCompletedMonasteries = new(WellKnownUsers.EighthExplorer, TourSeed.PublishedMonasteries.Id, new Location(45.1185, 19.9473));
        EighthExplorersCompletedMonasteries.RecordActivity(new Location(45.1185, 19.9473), EighthExplorersCompletedMonasteries.StartedAt.AddMinutes(1));
        EighthExplorersCompletedMonasteries.CompleteKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[0].Id, false, EighthExplorersCompletedMonasteries.StartedAt.AddMinutes(1));
        EighthExplorersCompletedMonasteries.RecordActivity(new Location(45.1394, 19.8935), EighthExplorersCompletedMonasteries.StartedAt.AddMinutes(3));
        EighthExplorersCompletedMonasteries.CompleteKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[1].Id, false, EighthExplorersCompletedMonasteries.StartedAt.AddMinutes(3));
        EighthExplorersCompletedMonasteries.RecordActivity(new Location(45.1478, 19.8017), EighthExplorersCompletedMonasteries.StartedAt.AddMinutes(4));
        EighthExplorersCompletedMonasteries.CompleteKeyPoint(TourSeed.PublishedMonasteries.KeyPoints[2].Id, true, EighthExplorersCompletedMonasteries.StartedAt.AddMinutes(4));

        EighthExplorersCompletedCastle = new(WellKnownUsers.EighthExplorer, TourSeed.ArchivedCastle.Id, new Location(45.6247, 20.0617));
        EighthExplorersCompletedCastle.RecordActivity(new Location(45.6247, 20.0617), EighthExplorersCompletedCastle.StartedAt.AddMinutes(3));
        EighthExplorersCompletedCastle.CompleteKeyPoint(TourSeed.ArchivedCastle.KeyPoints[0].Id, false, EighthExplorersCompletedCastle.StartedAt.AddMinutes(3));
        EighthExplorersCompletedCastle.RecordActivity(new Location(45.6232, 20.0638), EighthExplorersCompletedCastle.StartedAt.AddMinutes(9));
        EighthExplorersCompletedCastle.CompleteKeyPoint(TourSeed.ArchivedCastle.KeyPoints[1].Id, true, EighthExplorersCompletedCastle.StartedAt.AddMinutes(9));

        EighthExplorersCompletedBridges = new(WellKnownUsers.EighthExplorer, TourSeed.PublishedBridgesWithTwoKeyPoints.Id, new Location(45.2526, 19.8650));
        EighthExplorersCompletedBridges.RecordActivity(new Location(45.2526, 19.8650), EighthExplorersCompletedBridges.StartedAt.AddMinutes(2));
        EighthExplorersCompletedBridges.CompleteKeyPoint(TourSeed.PublishedBridgesWithTwoKeyPoints.KeyPoints[0].Id, false, EighthExplorersCompletedBridges.StartedAt.AddMinutes(2));
        EighthExplorersCompletedBridges.RecordActivity(new Location(45.2390, 19.8290), EighthExplorersCompletedBridges.StartedAt.AddMinutes(4));
        EighthExplorersCompletedBridges.CompleteKeyPoint(TourSeed.PublishedBridgesWithTwoKeyPoints.KeyPoints[1].Id, true, EighthExplorersCompletedBridges.StartedAt.AddMinutes(4));

        EighthExplorersActiveLakesideWithTwoRecordedPositions = new(WellKnownUsers.EighthExplorer, TourSeed.PublishedLakeside.Id, new Location(46.1005, 19.7633));
        EighthExplorersActiveLakesideWithTwoRecordedPositions.RecordActivity(new Location(46.1005, 19.7633), EighthExplorersActiveLakesideWithTwoRecordedPositions.StartedAt.AddMinutes(1));
        EighthExplorersActiveLakesideWithTwoRecordedPositions.CompleteKeyPoint(TourSeed.PublishedLakeside.KeyPoints[0].Id, false, EighthExplorersActiveLakesideWithTwoRecordedPositions.StartedAt.AddMinutes(1));
        EighthExplorersActiveLakesideWithTwoRecordedPositions.RecordActivity(new Location(46.0990, 19.7650), EighthExplorersActiveLakesideWithTwoRecordedPositions.StartedAt.AddMinutes(2));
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
        BuyersOlderAbandonedSkadarlija, BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions,
        EighthExplorersCompletedVineyards, EighthExplorersCompletedMonasteries, EighthExplorersCompletedCastle,
        EighthExplorersCompletedBridges, EighthExplorersActiveLakesideWithTwoRecordedPositions
    ];
}
