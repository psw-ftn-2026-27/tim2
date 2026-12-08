using Exploration.Tests.Integration.Seeds;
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

    static DiscountSeed()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        ExplorerScheduledVineyards = new(WellKnownUsers.Explorer, [new DiscountedProduct(TourSeed.PublishedVineyards.Id, TourSeed.PublishedVineyards.AuthorId)], 20, today.AddDays(5), today.AddDays(10), today);

        ExplorerActiveMonasteries = new(WellKnownUsers.Explorer, [new DiscountedProduct(TourSeed.PublishedMonasteries.Id, TourSeed.PublishedMonasteries.AuthorId)], 10, today, today.AddDays(6), today);

        ExplorerEndedEarlyBridges = new(WellKnownUsers.Explorer, [new DiscountedProduct(TourSeed.PublishedBridgesWithTwoKeyPoints.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.AuthorId)], 30, today, today.AddDays(6), today);
        ExplorerEndedEarlyBridges.EndEarly(today);

        SecondExplorerScheduledLakeside = new(WellKnownUsers.SecondExplorer, [new DiscountedProduct(TourSeed.PublishedLakeside.Id, TourSeed.PublishedLakeside.AuthorId)], 15, today.AddDays(2), today.AddDays(4), today);

        SecondExplorerActiveMountain = new(WellKnownUsers.SecondExplorer, [new DiscountedProduct(TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.AuthorId)], 25, today, today.AddDays(3), today);
    }

    public static Discount[] All => [ExplorerScheduledVineyards, ExplorerActiveMonasteries, ExplorerEndedEarlyBridges, SecondExplorerScheduledLakeside, SecondExplorerActiveMountain];
}
