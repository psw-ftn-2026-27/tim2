using Shared.Tests;
using Social.Domain.Clubs;

namespace Social.Tests.Integration.Seeds;

internal static class ClubSeed
{
    public static readonly Club HikingClub = new(WellKnownUsers.Explorer, "Planinari Fruške gore", "Vikend ture po stazama Fruške gore.", ["https://example.com/fruska-gora.jpg"]);
    public static readonly Club FortressGuides = new(WellKnownUsers.Explorer, "Vodiči kroz tvrđavu", "Zajednički obilasci podzemnih galerija Petrovaradinske tvrđave.", ["https://example.com/galerije.jpg", "https://example.com/sahat-kula.jpg"]);
    public static readonly Club SecondExplorersCyclingClub = new(WellKnownUsers.SecondExplorer, "Biciklisti uz Dunav", "Vožnje biciklom duž dunavskog keja.", ["https://example.com/biciklisti.jpg"]);
    public static readonly Club PhotographersWithTwoMembers;
    public static readonly Club ThirdExplorersSailingClub;

    static ClubSeed()
    {
        PhotographersWithTwoMembers = new(WellKnownUsers.SecondExplorer, "Fotografi Novog Sada", "Zajedničko fotografisanje grada i okoline.", ["https://example.com/fotografi.jpg"]);
        PhotographersWithTwoMembers.Join(WellKnownUsers.Explorer, new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc));
        PhotographersWithTwoMembers.Join(WellKnownUsers.ThirdExplorer, new DateTime(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc));

        ThirdExplorersSailingClub = new(WellKnownUsers.ThirdExplorer, "Jedriličari sa Palića", "Jedrenje vikendom na Paliću.", ["https://example.com/jedrilice.jpg"]);
        ThirdExplorersSailingClub.Join(WellKnownUsers.SecondExplorer, new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc));
    }

    public static Club[] All => [HikingClub, FortressGuides, SecondExplorersCyclingClub, PhotographersWithTwoMembers, ThirdExplorersSailingClub];
}
