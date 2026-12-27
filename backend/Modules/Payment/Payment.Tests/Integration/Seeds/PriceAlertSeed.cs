using Exploration.Tests.Integration.Seeds;
using Payment.Domain.PriceAlerts;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class PriceAlertSeed
{
    // The Mountain tour costs 3000 EC and is on a 25 % discount today, so the discounted price is
    // the one closer to its target than the regular price of Skadarlija.
    public static readonly PriceAlert ThirdExplorerMountainOnDiscount = new(WellKnownUsers.ThirdExplorer, TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.Name, 2000, 3000);
    public static readonly PriceAlert ThirdExplorerSkadarlija = new(WellKnownUsers.ThirdExplorer, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Name, 100, 800);
    // The tour was archived after the alert was set.
    public static readonly PriceAlert ThirdExplorerArchivedCastle = new(WellKnownUsers.ThirdExplorer, TourSeed.ArchivedCastle.Id, TourSeed.ArchivedCastle.Name, 100, 500);

    // Ten alerts, as many as one user can have.
    public static readonly PriceAlert[] FourthExplorerTenGalleryAlerts =
    [
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 410, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 420, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 430, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 440, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 450, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 460, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 470, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 480, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 490, 500),
        new(WellKnownUsers.FourthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 499, 500),
    ];

    // The Mountain tour costs 2250 EC today, below this target; the user has not been told yet.
    public static readonly PriceAlert FifthExplorerReachedMountain = new(WellKnownUsers.FifthExplorer, TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.Name, 2500, 3000);
    public static readonly PriceAlert FifthExplorerTriggeredGallery;

    // Ten alerts, one of them already triggered, so there is room for one more.
    public static readonly PriceAlert[] SixthExplorerNineActiveAndOneTriggeredAlert;

    static PriceAlertSeed()
    {
        FifthExplorerTriggeredGallery = CreateTriggeredGalleryAlert(WellKnownUsers.FifthExplorer);
        SixthExplorerNineActiveAndOneTriggeredAlert =
        [
            .. Enumerable.Range(1, 9).Select(targetPrice => new PriceAlert(WellKnownUsers.SixthExplorer, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, targetPrice, 500)),
            CreateTriggeredGalleryAlert(WellKnownUsers.SixthExplorer),
        ];
    }

    public static PriceAlert[] All => [ThirdExplorerMountainOnDiscount, ThirdExplorerSkadarlija, ThirdExplorerArchivedCastle, .. FourthExplorerTenGalleryAlerts, FifthExplorerReachedMountain, FifthExplorerTriggeredGallery, .. SixthExplorerNineActiveAndOneTriggeredAlert];

    // The Gallery tour is not on a discount any more, so it costs its regular price again.
    private static PriceAlert CreateTriggeredGalleryAlert(Guid userId)
    {
        var alert = new PriceAlert(userId, TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, 450, 500);
        alert.Trigger(400, DateTime.UtcNow);
        return alert;
    }
}
