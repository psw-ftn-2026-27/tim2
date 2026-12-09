using Exploration.Tests.Integration.Seeds;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class DiscountSeed
{
    public static readonly Discount ExplorerScheduledVineyards;
    public static readonly Discount ExplorerActiveMonasteries;
    public static readonly Discount ExplorerEndedEarlyBridges;
    public static readonly Discount SecondExplorerScheduledLakeside;
    public static readonly Discount SecondExplorerActiveMountain;
    public static readonly Discount SecondExplorerActiveSynagogue;
    // The tour was archived after the discount was made; the discount stays, the tour cannot be bought.
    public static readonly Discount ExplorerActiveArchivedCastle;

    static DiscountSeed()
    {
        var today = DiscountCalendar.Today();

        ExplorerScheduledVineyards = new(WellKnownUsers.Explorer, [new DiscountedProduct(TourSeed.PublishedVineyards.Id, TourSeed.PublishedVineyards.AuthorId)], 20, new DiscountPeriod(today.AddDays(5), today.AddDays(10), today));

        ExplorerActiveMonasteries = new(WellKnownUsers.Explorer, [new DiscountedProduct(TourSeed.PublishedMonasteries.Id, TourSeed.PublishedMonasteries.AuthorId)], 10, new DiscountPeriod(today, today.AddDays(6), today));

        // Made three days ago, so it applied for three days before it was ended today.
        ExplorerEndedEarlyBridges = new(WellKnownUsers.Explorer, [new DiscountedProduct(TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.AuthorId)], 30, new DiscountPeriod(today.AddDays(-3), today.AddDays(3), today.AddDays(-3)));
        ExplorerEndedEarlyBridges.EndEarly(today);

        SecondExplorerScheduledLakeside = new(WellKnownUsers.SecondExplorer, [new DiscountedProduct(TourSeed.PublishedLakeside.Id, TourSeed.PublishedLakeside.AuthorId)], 15, new DiscountPeriod(today.AddDays(2), today.AddDays(4), today));

        SecondExplorerActiveMountain = new(WellKnownUsers.SecondExplorer, [new DiscountedProduct(TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.AuthorId)], 25, new DiscountPeriod(today, today.AddDays(3), today));

        // The same percent as the Mountain discount, so the two are told apart by name.
        SecondExplorerActiveSynagogue = new(WellKnownUsers.SecondExplorer, [new DiscountedProduct(TourSeed.PublishedSynagogueWithSecretOnVisibleKeyPoint.Id, TourSeed.PublishedSynagogueWithSecretOnVisibleKeyPoint.AuthorId)], 25, new DiscountPeriod(today, today.AddDays(3), today));

        ExplorerActiveArchivedCastle = new(WellKnownUsers.Explorer, [new DiscountedProduct(TourSeed.ArchivedCastle.Id, TourSeed.ArchivedCastle.AuthorId)], 5, new DiscountPeriod(today, today.AddDays(3), today));
    }

    public static Discount[] All => [ExplorerScheduledVineyards, ExplorerActiveMonasteries, ExplorerEndedEarlyBridges, SecondExplorerScheduledLakeside, SecondExplorerActiveMountain, SecondExplorerActiveSynagogue, ExplorerActiveArchivedCastle];
}
