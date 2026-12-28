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

    public static PriceAlert[] All => [ThirdExplorerMountainOnDiscount, ThirdExplorerSkadarlija, ThirdExplorerArchivedCastle, .. FourthExplorerTenGalleryAlerts];
}
