using Games.Domain.TreasureHuntBadges;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

// The badges were awarded when their treasure hunts were archived; the times are fixed, so they are read back exactly as seeded.
internal static class TreasureHuntBadgeSeed
{
    public static readonly TreasureHuntBadge ExplorersGoldLimanPark;
    public static readonly TreasureHuntBadge SecondExplorersSilverLimanPark;
    public static readonly TreasureHuntBadge ExplorersBronzeDeletedTreasureHunt;

    static TreasureHuntBadgeSeed()
    {
        ExplorersGoldLimanPark = new(
            WellKnownUsers.Explorer,
            TreasureHuntSeed.ArchivedLimanPark.Id,
            TreasureHuntSeed.ArchivedLimanPark.Name,
            new BadgePlace(1),
            new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc));

        SecondExplorersSilverLimanPark = new(
            WellKnownUsers.SecondExplorer,
            TreasureHuntSeed.ArchivedLimanPark.Id,
            TreasureHuntSeed.ArchivedLimanPark.Name,
            new BadgePlace(2),
            new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc));

        // Awarded before the Liman park badge; its treasure hunt was archived and deleted afterwards, so no seeded treasure hunt has this ID.
        ExplorersBronzeDeletedTreasureHunt = new(
            WellKnownUsers.Explorer,
            Guid.Parse("00000000-0000-0000-0000-0000000000d1"),
            "Petrovaradinski podzemni hodnici",
            new BadgePlace(3),
            new DateTime(2026, 10, 15, 18, 30, 0, DateTimeKind.Utc));
    }

    public static TreasureHuntBadge[] All =>
    [
        ExplorersGoldLimanPark, SecondExplorersSilverLimanPark, ExplorersBronzeDeletedTreasureHunt
    ];
}
