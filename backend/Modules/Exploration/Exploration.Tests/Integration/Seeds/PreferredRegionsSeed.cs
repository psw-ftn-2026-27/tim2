using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// Belgrade center holds the hidden first key points of two published tours: Avala, whose author is
/// Explorer, and Skadarlija, which ThirdExplorer has bought (see TourPurchaseSeed).
/// </summary>
internal static class PreferredRegionsSeed
{
    public static readonly PreferredRegions ExplorersBelgradeAndFruskaGora;
    public static readonly PreferredRegions BuyersBelgrade;

    static PreferredRegionsSeed()
    {
        ExplorersBelgradeAndFruskaGora = new(WellKnownUsers.Explorer);
        ExplorersBelgradeAndFruskaGora.AddRegion("Centar Beograda", new RegionArea(new Location(44.8176, 20.4569), 3));
        ExplorersBelgradeAndFruskaGora.AddRegion("Fruška gora", new RegionArea(new Location(45.1497, 19.8603), 5));

        BuyersBelgrade = new(TourPurchaseSeed.Buyer);
        BuyersBelgrade.AddRegion("Stari grad", new RegionArea(new Location(44.8176, 20.4569), 3));
    }

    public static PreferredRegions[] All => [ExplorersBelgradeAndFruskaGora, BuyersBelgrade];
}
