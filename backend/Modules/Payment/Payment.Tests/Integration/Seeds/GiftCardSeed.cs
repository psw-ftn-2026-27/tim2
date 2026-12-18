using Payment.Domain.GiftCards;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class GiftCardSeed
{
    public static readonly GiftCard ExplorerToSecondExplorer;
    public static readonly GiftCard SecondExplorerToExplorer;
    public static readonly GiftCard SecondExplorerToThirdExplorer;
    public static readonly GiftCard SecondExplorerToExplorerUsed;
    public static readonly GiftCard SecondExplorerToExplorerExpired;
    public static readonly GiftCard SecondExplorerToWealthyBuyer;

    static GiftCardSeed()
    {
        ExplorerToSecondExplorer = new(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Za tvoju sledecu turu", DateTime.UtcNow);
        SecondExplorerToExplorer = new(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 20, "Hvala za savet", DateTime.UtcNow);
        SecondExplorerToThirdExplorer = new(WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, 30, "Srecan rodjendan", DateTime.UtcNow);

        SecondExplorerToExplorerUsed = new(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 40, "Za muzej", DateTime.UtcNow);
        SecondExplorerToExplorerUsed.Use(WellKnownUsers.Explorer, DateTime.UtcNow);

        SecondExplorerToExplorerExpired = new(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 60, "Stari poklon", DateTime.UtcNow.AddYears(-4));

        SecondExplorerToWealthyBuyer = new(WellKnownUsers.SecondExplorer, WalletSeed.WealthyBuyer, 300, "Za tvrdjavu", DateTime.UtcNow);
    }

    public static GiftCard[] All => [ExplorerToSecondExplorer, SecondExplorerToExplorer, SecondExplorerToThirdExplorer, SecondExplorerToExplorerUsed, SecondExplorerToExplorerExpired, SecondExplorerToWealthyBuyer];
}
